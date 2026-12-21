using OneColumnEncoder.ToolManagement;
using System.Runtime.Intrinsics.X86;

namespace OneColumnEncoder.CPU;

/// <summary>
/// CPU instruction-set capability probes, mirroring the feature checks the bundled
/// mvutensils plugin performs in its own src/CPU.cpp (CPUID feature bits plus OS XSAVE
/// state), so bundled per-ISA builds can be matched to the running CPU. Probes are
/// guarded like AutoToolImport.DetectAvx512Support: exotic hosts or old OSes must never
/// crash callers, in which case the capability is assumed unsupported.
/// </summary>
public static class CpuIsa
{
    /// <summary>
    /// True when the CPU and OS both support AVX2 (Avx2.IsSupported validates the CPUID
    /// AVX2 bit and OS XMM/YMM state enablement, like CPU.cpp's ymm check).
    /// </summary>
    public static bool SupportsAvx2 { get; } = DetectAvx2Support();

    /// <summary>
    /// True for Zen4-class CPUs: AVX-512 (AutoToolImport.SupportsAvx512 = CPUID flags +
    /// OS ZMM state, like CPU.cpp's zmm check) plus the BF16 bit (leaf 7 subleaf 1 eax
    /// bit 5, the same probe CPU.cpp reports as MVU_CPU_AVX512BF16). Covers Zen 4/5 and
    /// BF16-equipped Xeons — the CPUs a -march=znver4 build targets — while Ice Lake-class
    /// AVX-512 (no BF16) is excluded.
    /// </summary>
    public static bool SupportsZen4ClassAvx512 { get; } = DetectZen4ClassAvx512Support();

    private static bool DetectAvx2Support()
    {
        try { return Avx2.IsSupported; }
        catch { return false; }
    }

    private static bool DetectZen4ClassAvx512Support()
    {
        try
        {
            return AutoToolImport.SupportsAvx512 && (X86Base.CpuId(7, 1).Eax & (1 << 5)) != 0;
        }
        catch { return false; }
    }
}