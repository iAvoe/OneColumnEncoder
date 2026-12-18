# OneColumnEncoder

一款基於 .NET 9/WPF 的次時代智慧影片編碼輔助工具。主要流程圍繞“導入工具和編碼器、導入影片或腳本源、分析源影片、訂製編碼命令、自訂並行策略、編碼監控、中斷與封裝”展開。

<p align="center"><img src="../WireframeMockups/Logo-v2-final-1000x1000.png" alt="Logo" width=500></p>

## 功能概述

**驗證源與環境**
- 根據 ffprobe 讀數驗證源影片
- 檢查當前的環境與配置是否正確
- 提供包含成功、警告和錯誤狀態的源檢查清單與強行繞過功能

**高級平行處理**
- 在指定執行緒數量的基礎上，支持逐物理核心和 NUMA 節點綁定設置

**編碼器壓制參數配置**
- 提供方便的 UI 控制項來配置影片壓製參數
- 提供單圖壓制 A/B 對比預覽器

**影片濾鏡配置**
- 提供 FFMPEG-VS-AVS 濾鏡編輯器
- 自動編寫基本的 AviSynth、VapourSynth 腳本（解碼→Y4M）
- 為 FFMPEG-VS-AVS 生成多種濾鏡：
  - VFR→CFR（僅 ffmpeg）
  - SAR 修復（僅 ffmpeg，`libplacebo=reset_sar`）
  - 去色帶（ffmpeg `libplacebo`，其全部參數緊跟在 SAR 修復之後）
  - 旋轉
    - 旋轉模式：0 / 90° / 180° / 270°
  - 翻轉
    - 水平翻轉、垂直翻轉（ffmpeg 用核取方塊；AviSynth 與 VapourSynth 各為獨立濾鏡行）
  - 色彩空間轉換
    - 已識別的源色彩空間提示（用來說明某一行為何未列出）
    - HDR 峰值亮度（nits，AviSynth 與 VapourSynth 分頁共用）
    - 幀伺服器插件載入命令
    - NCG→709、WCG→709、HDR→SDR、HDR WCG→SDR 709、HLG→SDR
    - Dolby Vision SDR→709、Dolby Vision HDR→SDR
  - 色度二次採樣
    - →422、→420
  - 降噪（hqdn3d，AviSynth 與 ffmpeg）
    - 亮度空間強度、色度空間強度、亮度時間強度、色度時間強度（各自帶啟用核取方塊，未勾選的參數不會寫入腳本，ffmpeg 會由 ls 自行推導 cs/lt/ct）
    - 僅 AviSynth：Y / U / V 平面開關
  - 降噪（nlmeans_vulkan，僅 ffmpeg）
    - 插件參數列表、搜索半徑
  - 裁切
    - 裁切寬度、裁切高度
  - 縮放（統一的 `libplacebo` 解析度濾鏡，上採樣與下採樣採用不同策略）
    - 目標寬度、目標高度
    - 上採樣/下採樣策略開關、鎖定寬高比開關
  - 模糊（AviSynth、VapourSynth）
    - 模糊半徑、負半徑轉銳化開關
  - 銳化（ASharp，AviSynth 與 VapourSynth）
    - 最大強度、敏感度
    - 壓縮塊狀偽影抑制，以及其塊邊緣抑制強度
  - 銳化（cas / CAS_avs / cas_vs，三種分頁均可用）
    - 強度
    - 處理平面：ffmpeg 為位域滑桿，VapourSynth 為平面序號核取方塊，AviSynth 為 Y / U / V 開關
  - 銳化（unsharp，僅 ffmpeg）
    - 亮度矩陣寬/高（帶復用開關）、亮度強度、轉模糊開關
    - 色度平面：按比例聯動開關、矩陣寬/高、強度、轉模糊開關
    - Alpha 平面：矩陣寬/高（帶復用開關）、強度、轉模糊開關
  - 直方圖均衡（histeq，僅 ffmpeg）
    - 強度、力度、去帶狀等級（none / weak / strong）
  - 亮度/對比度/飽和度/gamma（eq，僅 ffmpeg）
    - 亮度、對比度、飽和度與 gamma 各自帶啟用核取方塊，未勾選的參數不會寫入腳本
    - 亮度、對比度與 gamma 帶使用負值開關；gamma 帶黑化開關，可拆分為 gamma_r / gamma_g / gamma_b 三通道，另有 gamma 權重
  - 色彩平衡（colorbalance，僅 ffmpeg）
    - 簡單模式：R / G / B 色調，各帶啟用與反相核取方塊；單一色調同步調整陰影、中間調與高光
    - 進階模式：各通道的陰影/中間調/高光（rs / rm / rh、gs / gm / gh、bs / bm / bh）獨立控制，各帶啟用與反相核取方塊
  - 字幕燒錄
  - 多濾鏡串聯範例（僅 ffmpeg）
- 為 VapourSynth 提供額外的 OpenCL 濾鏡（vs-zipcl）：
  - OpenCL 設備序號、插件載入行、fmtconv 位深轉換進/出行、所有濾鏡共用的 `num_streams`
  - 去色帶
    - 迭代次數、閾值、半徑、顆粒、抖動算法與抖動開關、平面 0-3
  - 非局部均值降噪
    - 時間半徑、空間半徑、匹配塊半徑、強度、權重模式與權重參考、通道（auto / Y / UV / YUV / RGB）
  - 高斯模糊
    - 高斯 sigma
- 提供單圖 AviSynth A-B 預覽器
- 提供單圖 VapourSynth A-B 預覽器

**可控自動化**
- 自動生成影片壓製參數，並生成音訊壓製命令
- 支持高級壓制模式：
  - **隊列模式**：一次進行一系列影片源的濾鏡處理和壓製
  - **拼接模式/合併模式**: 一次進行多個影片源的拼接、濾鏡處理和壓制
  - **重分集模式**: 一次進行多個影片源的虛擬重組與再切割，以修正合併盤與肉醬盤，或誤切分的影片源

在合併模式裡，如果選擇 AAC 或 Opus 這類音訊重編碼，會把音訊單獨拆成一條 ffmpeg 壓制命令，再接一條最終封裝命令，命令列表會變成“影片壓製 → 音訊壓製 → 封裝”。

**可編輯藍光章節導入**
- 直接導入 BDMV 結構下的 PLAYLIST 列表，解析並自訂藍光章節選取

**取段打樣**
- 基於 FFMPEG-VS-AVS 命令列實現的片段截取壓製
- 提供方便截取時間或幀號段的操作介面

**壓制監控系統**
- 監控壓制進程的記憶體使用詳情
- 拆分查看上游和下游（編碼器）日誌
- 選擇性地中斷上游和下游（編碼器）進程

**覆防寫**
- 基於待覆蓋檔案大小的冷卻時間防呆設計

## 軟體截圖

本軟體支援多語言，但為減少圖片數量而在此統一用了英語文本截圖。圖片中可能會有一些過時的 UI 元素或文本，但整體布局和功能區域劃分仍然適用。請以實際使用版本為準。

<p align="center">
<img src="../WireframeMockups/1-Main-Page-v4.png" alt="Main Window" width="600" /></br>
<sup><i>首頁</i></sup></br>
<img src="../WireframeMockups/2-Filter-Scribe-v5.webp" alt="Script Scribe Window" width="1200" /></br>
<sup><i>濾鏡編輯器</i></sup></br>
<img src="../WireframeMockups/3-Encoder-Settings.png" alt="Encoder Setting Window" width="900" /></br>
<sup><i>編碼器/壓制設置</i></sup></br>
<img src="../WireframeMockups/4-Parallelism-Setting-v5.png" alt="Parallelism Setting Window" width="400" /></br>
<sup><i>平行運算設置</i></sup></br>
<img src="../WireframeMockups/5-Clip-Sampler.png" alt="Clip Sampler Window" width="400" /></br>
<sup><i>取段打樣器</i></sup></br>
<img src="../WireframeMockups/6-Encoding-Monitor-v4.png" alt="Encoding Monitor Window" width="850" /></br>
<sup><i>壓制監視器</i></sup></br>
<img src="../WireframeMockups/7-Warning-Modal-OW-Guard.png" alt="Warning Modal & Overwrite Protection" width="350" /></br>
<sup><i>報錯窗口與覆防寫功能</i></sup></br>
<img src="../WireframeMockups/8-BD-Playlist-Selector-v2.png" alt="Blu-Ray Playlist Selector" width="500" /></br>
<sup><i>藍光播放列表選擇器</i></sup></br>
<img src="../WireframeMockups/9-Episode-Repart-Editor-v4.png" alt="Repart Editor" width="650" /></br>
<sup><i>重分集編輯器</i></sup></br>
<img src="../WireframeMockups/10-Settings-v3.png" alt="Settings" width="400" /></br>
<sup><i>程序設定</i></sup></br>
<img src="../WireframeMockups/11-Subtitle-Track-Editor.png" alt="Sub Track Editor" width="500" /></br>
<sup><i>字幕軌道編輯器（隊列模式）</i></sup></br>
</p>

## 運行要求

- Windows 10/11 x64
  - 推薦 1809 / 21H2（LTSC）或更高版本，最低 1607

### 下載軟體本體

- [GitHub 發布頁](https://github.com/iAvoe/OneColumnEncoder/releases)

### 下載編碼相關工具

你可以根據此教學來尋得合適的工具：
- [Encoding Tools Download Tutorial](https://github.com/iAvoe/encoding-tools-download-tutorial)

若需急用之，也可直接下載並直接使用附帶的工具（不推薦但可以）

**支持的管道上遊程序（解碼與濾鏡工具）**
- ffmpeg
- vspipe（支持 API 3.0、4.0 自動辨識）
- avs2yuv
- avs2pipemod
- SVFI

**支持的管道下遊程序（編碼器）**
- x264 core 165 或更新
- x265 v4.2 或更新
- SVT-AV1 v4.1 或更新

> 使用最新版本的編碼器有助於提高性能（速度、畫質、壓縮率），以及更小的記憶體洩露機率

## 圖示使用

- Azure icons: [azureicons.com](https://www.azureicons.com)
- 單色小圖示 by NiewBie: [GitHub/Niewbie](https://github.com/Nieobie/Game-Icon-Pack)

## NuGet 包使用

- 藍光播放列表解析器 by [tautcony](https://github.com/tautcony): [ChapterTool Core](https://github.com/tautcony/ChapterTool/pkgs/nuget/ChapterTool.Core)

---

## 驗證狀態

**已驗證 OS**
- Windows 10 22H2
- Windows 11 25H2

**已驗證 CPU**
- Core i5 7600k（4C4T）
- Ryzen 9 9900X（2CCD 12C24T）
- EPYC 7R13（6CCD 48C96T）
- Intel i7 14700K

> 包括 L3 快取大小與 CCD 分組辨識能力的檢測

**長隊列任務**
- 圓滿完成了 30+ 4K 影片的長隊列壓製的測試（3 天無人值守）

---

## 打賞資訊

開發這些工具並不容易。如果這套工具提高了你的效率，那麼不妨贊助或推廣一下。

<p align="center"><img src="../WireframeMockups/bmc_qr.png" alt="支持一下 -_-" width="300"><br>
<img src="../WireframeMockups/pp_tip_qr.png" alt="支持一下 =_=" width="300"><br>
<img src="../WireframeMockups/qr_ap.png" alt="支持一下 w_w" width="300"><br>
<img src="../WireframeMockups/qr_wx.png" alt="支持一下 @_@" width="300"></p>

## 項目狀態

### 已完成

#### 應用框架與主介面

- WPF 應用啟動、主窗口和主介面布局已經實現，入口在 `App.xaml.cs`、`MainWindow.xaml`、`Views/MainUI.xaml`
- `MainVM` 負責主介面模組編排，包括工具區、源導入區、分析區、檢查卡、編碼設置區和啟動區
- 模態窗口導航、遮罩狀態、關閉命令和基礎命令模型已經實現
- 多語言切換機制已經接入主要界面、卡片、按鈕和模態窗文本

#### 工具導入與選擇

- 支持導入、替換、刪除和選擇外部工具
- 已定義並支持的上游工具包括 `ffmpeg.exe`、`vspipe.exe`、`avs2yuv.exe`、`avs2pipemod.exe`、`one_line_shot_args.exe`
- 已定義並支持的編碼器包括 `x264.exe`、`x265.exe`、`svtav1encapp.exe`
- 已定義並支持的分析和依賴項包括 `ffprobe.exe`、`avisynth.dll`
- 工具版本檢測、檔案名校驗、工具分區、預設選擇和依賴/來源相容性刷新已經實現

#### 源導入與腳本生成

- 支持導入普通影片源、AviSynth 腳本、VapourSynth 腳本和 SVFI ini 源
- 支持源檔案路徑持久化，並在啟動時回填仍存在的源文件
- 一鍵生成 AviSynth / VapourSynth 腳本已經實現，會寫出 `.avs` 和 `.vpy` 文件並回填到腳本源卡片
- 源類型與上游工具之間的選擇聯動已經實現
  - 例如 `vspipe.exe` 對應 `.vpy`，`avs2yuv.exe` / `avs2pipemod.exe` 對應 `.avs`

#### ffprobe 源分析與源檢查

- `ffprobe` JSON 分析已經實現，並可複製原始分析結果
- 源檢查卡已經解析並展示 progressive、位深、幀率、SAR、色彩元數據、chroma、HDR / Dolby Vision 源資訊等檢查項
- 源檢查問題查看、檢查清單狀態刷新和手動繞過已經接入主流程

#### 編碼前置檢查

- 編碼前置檢查卡已經實現硬體和軟體檢查項
- 已包含 AC 電源、輸出目錄、磁碟空間、寫權限、輸出文件覆蓋、AviSynth / L-SMASH 相關檢查
- 編碼前置問題查看、重新評估和手動繞過已經接入啟動按鈕狀態

#### 編碼參數配置

- x264 / x265 / SVT-AV1 的 CRF / ABR 基礎參數配置已經實現
- 編碼預設、關鍵影格間隔和部分第三方參數開關已經實現並持久化
- 編碼設置卡片會顯示當前編碼參數摘要
- 編碼管線會根據當前配置生成對應編碼器參數
- ffprobe 自動參數現在也會在元數據存在時補充 HDR mastering display 與 content light level；源檢查副標題會直接顯示 HDR / Dolby Vision 源資訊

#### 編碼命令生成與啟動

- Y4M 管線命令生成已經實現，支持多種上游工具輸出到 x264 / x265 / SVT-AV1
- 命令生成會結合 ffprobe 資訊生成色彩、range、chroma、lookahead、HDR mastering display、content light level 等參數；幀數只有在原始元數據裡本來就可靠時才會使用
- 啟動編碼前會彈出命令確認窗口，確認後進入編碼監控窗口

#### 採樣片段

- 支持按時間或幀號選擇片段，並支持時間與幀號轉換
- 採樣片段會以 sample 模式打開編碼監控流程
- SVFI / OneLineShotArgs 當前不支持採樣片段，主介面已有禁用提示

#### 編碼監控與進程執行

- 支持啟動上游進程和編碼器進程，並將上游 stdout 管道傳給編碼器 stdin
- 支持讀取上遊程序與下遊程序（編碼器）stderr、日誌摺疊、保存日誌、查看編碼命令和調整日誌字號
- 在總幀數可靠時支持編碼進度、已寫幀數、當前/預計輸出大小、耗時、剩餘時間和完成時間估算
- 支持記憶體占用、工作集峰值、Page Fault、記憶體壓力和記憶體範圍條統計
- 支持中斷上游或編碼器進程，編碼完成後才能關閉窗口

#### 並行基礎能力

- NUMA 節點枚舉、CPU 拓撲讀取、CPU Sets 分配和編碼器執行緒數限制已有實現
- 並行設置可以保存並應用到編碼監控啟動的上遊程序與下遊程序（編碼器）進程
- 編碼器執行緒數會傳給 x264 / x265 參數，SVT-AV1 當前沒有執行緒參數生成

#### 多開（Run multiple instances）

- 單個 1cenc 實例裡，下游編碼器執行緒一次只能綁定到一個 NUMA 節點；如果壓制任務數量較多，而機器還有空餘 NUMA 節點，可以啟動與可用 NUMA 節點數量相同的程序實例，並讓每個實例各自處理隊列中的一部分任務，從而把所有節點都用滿。
- 區分這些實例很簡單，只要看標題列或任務欄裡的 `1cenc · PID xxxxx · vX.Y.Z` 即可。PID 是進程的臨時編號，在運行期間唯一，不同實例不會重複。

#### 應用配置與持久化

- 應用配置、工具路徑、源路徑、編碼參數和並行參數的 JSON 保存/載入基礎邏輯已經實現
- 語言配置已經接入保存和載入

#### 輸出檔案名工具

- 支持路徑預覽、剪貼簿、非法字元、保留名和長度檢查
- 確認後會回填輸出設置卡片

#### UI 組件

- 卡片、按鈕組、下拉菜單、設置項容器、檢查清單、整數滑塊、片段範圍選擇器、記憶體範圍條和列文本組件已有實現
- 當前使用到的單向 UI 轉換器已經滿足現有綁定需求

#### 編碼參數配置細節

- `EncoderConfM.CustomParams` 會被保存，且已經被 `EncodingPipeline` 拼入最終編碼命令
- "自訂參數"區域改為直接讀寫一個自由文本參數實現
- x264 / x265 / SVT-AV1 的參數覆蓋範圍仍有限，但已堪用

#### 腳本編輯器

- 腳本編輯器窗口、AVS / VPY 編輯區、複製完整腳本和複製輸入輸出片段
- "另存新檔文件"已實現
- "確認"已實現腳本保存和回填
  - 為簡化邏輯，實現和一鍵生成按鈕一樣會同時保存 AVS 和 VPY 腳本

#### 主介面 Best Practices 檢查卡

- `BestPracsSelfCheckCardVM` 是自查參考卡，不參與編碼啟動前的阻塞條件
- 無 `RunAllChecks()`、無 `IsBypassed`、無 Inspect/Bypass 按鈕
- 通過 `Subtitle` 屬性在 UI 上明確標識為僅供參考

#### 應用設定 → 文件覆蓋

文件覆蓋設置會在展示壓制命令並確認後，如果輸出文件已存在，則追加覆蓋確認彈出視窗，並按被覆蓋檔案大小延遲啟用確認按鈕

#### 隊列模式

已實現並驗證，確認可用

#### 合併模式

已實現並驗證，確認可用

#### 腳本編輯器擴展

已實現並驗證，確認可用

#### 重分集模式

已實現並驗證，確認可用

#### 字幕軌道編輯器

- 源附帶字幕軌道會在封裝編輯器中保留 ffprobe 提取的語言和時長元數據
- 導入的字幕文件會被校驗，其最後一個字幕片段的結束時間會作為軌道時長
- 源附帶的字幕軌道和導入的字幕文件有分色顯示功能
- 已測試：調整源附帶字幕“默認”的命令列生成效果正常
- 已測試：源附帶字幕的元數據解析全部正常
- 已測試：ISO 639-2 語言代碼識別正常
- 已測試：隊列模式
- 已測試：合併模式

---

### 未驗證

### 完全沒做

---

### 死胡同

#### P-Core / E-Core 最佳化

由於需要修改上遊程序和編碼器原始碼，該功能無法實現
- UI 中 P-Core / E-Core 相關核取方塊處於禁用狀態
- 這本質上屬於 CISC 與 RISC 處理器廠商的職責範疇

#### Large Pages 實現

由於需要修改上遊程序和編碼器原始碼，該功能無法實現

#### 自動生成關鍵影格 qpfile

由於行為過於複雜且耗時，實現失敗
- 必須使用比影片編碼器自帶方法更好的轉場檢測功能
- 比影片編碼器更好的轉場檢測功能更慢，會大幅增加整體壓制耗時
- 最終預期的壓縮率和畫質提升平均只有（不經過該功能壓制結果的）5%

---

### 主要原始碼位置

- `Commands/`：用戶操作命令、模態窗打開關閉、保存載入和編碼啟動入口
- `Pipeline/`：編碼命令列構建、幀數和混流
- `FFmpeg/`：ffprobe 分析和 FFmpeg 進程/參數輔助
- `ToolManagement/`：工具註冊、版本檢測和相容性規則
- `ScriptGeneration/`：AVS/VPY 腳本模板
- `CPU/` / `Hardware/`：CPU / NUMA 拓撲、執行緒集和 OpenCL 檢測
- `Persistence/`：JSON 保存/載入基類別
- `FileManagement/`：源路徑路由、文件選擇器和輸出路徑輔助
- `Models/`：配置模型、工具定義、語言資源、檢查清單和數據 DTO
- `ViewModels/`：主介面、模態窗和卡片狀態管理
- `Views/`：WPF 窗口和界面 XAML
- `Components/`：復用 UI 控制項
- `Converters/`：WPF 綁定轉換器

#### 測試與工程化

- 當前沒有單元測試、整合測試或自動化 UI 測試項目
  - 許多方案還未完全支持 .Net 9.0 的項目
- README 中尚未包含構建、運行、依賴工具準備和典型工作流說明（不過已在用法說明窗口 / AppUsageModal 中提供）

---

## 確認窗口（ConfirmationModal）出現位置

- 啟動編碼前的命令確認，以及輸出文件覆蓋確認：`Commands/StartEncCmd.cs`
- 採樣片段啟動前的命令確認：`ViewModels/SampleClipVM.cs`
- 編碼監控裡的“查看編碼命令”：`ViewModels/EncodingMonitorVM.cs`
- 腳本生成後的複製/保存結果提示：`ViewModels/ScriptScribeVM.cs`、`Commands/SaveLoad/OneClickScriptGenCmd.cs`
- 源分析和檢查結果提示：`Commands/AnalyzeSrcVideoCmd.cs`、`Commands/OpenRawAnalysisCmd.cs`、`Commands/InspectEncProblemsCmd.cs`、`Commands/InspectSrcProblemsCmd.cs`
- 工具導入/文件選擇時的二次確認：`Commands/ImportToolCmd.cs`、`FileManagement/SrcFilePicker.cs`

## 設置數據儲存位置

所有持久化配置數據以 **JSON 文件** 形式儲存在 `{應用程式基目錄}\1cenc\` 下：

| 文件 | 內容 |
|------|------|
| `appconfig.json` | 應用設定（覆蓋保護配置、語言選擇） |
| `appdata.json` | 工具路徑/版本/大小、源影片路徑、輸出目錄 |
| `encodingconfig.json` | 編碼器參數（CRF/ABR、關鍵影格、預設、x264/x265/SVT-AV1 自訂參數） |
| `parallelismconfig.json` | 並行設置（NUMA 節點 ID、CPU 偏好、執行緒數） |

**持久化基類別：**`Persistence\SaveLoadBase.cs` 的配置模型繼承自 `SaveLoadBase<T>`，通過 `Save()` / `Load()` 提供 JSON 序列化/反序列化。

**其他持久化數據（用戶選擇路徑，不在 `\1cenc\` 中）：**
- 生成的腳本檔案（`.avs` / `.vpy` / `.txt`）經由 `ViewModels\FilterScribeVM.cs` 和 `Commands\SaveLoad\OneClickScriptGenCmd.cs`
- stderr 日誌檔案（`upstream-stderr.txt`、`downstream-stderr.txt`）保存到輸出目錄，經由 `ViewModels\EncodingMonitorVM.cs`

---

## 免責聲明

### 責任限制

因使用或無法使用本軟體所導致的任何直接、間接、附帶、特殊或後果性損害（包括但不限於商業利潤損失、業務中斷、電腦系統損壞、資料遺失及商譽損害），即使已被告知此類損害的可能性，開發者亦不承擔任何責任。使用者應自行承擔使用本軟體的一切風險。

### 關於硬體損壞的說明

影片壓製屬於長時間持續高負載 CPU 計算任務。在此場景下，包括但不限於以下情況可能對硬體造成損害：
- 散熱器安裝不當、超頻不穩定或電壓設置過高，可能導致處理器加速老化、電氣短路等硬體故障
- 極端負載可能導致系統無響應、藍屏當機，進而造成資料損壞或遺失

### 本軟體提供的保護措施

1. **x265 壓力測試預設**：提供用於驗證系統穩定性的 x265 壓力測試預設。但該測試的實際負載取決於輸入影片的內容複雜度，建議使用與目標壓製任務一致的測試影片作為源文件進行驗證。
    - 由於該測試的壓力可能會比 Prime95 等傳統壓力測試工具更加暴烈，因此運行該測試本身就存在一定風險，只建議在全程監控溫度和系統狀態的前提下運行，並且在開始測試前先做好數據備份。
2. **避免進程優先度控制**：本軟體不會提高編碼任務的進程優先度，以確保在編碼器無響應時，操作系統及其他程序仍能正常響應。
3. **文件覆蓋保護**：在編碼啟動前，如果輸出文件已存在，會彈出確認窗口並根據被覆蓋檔案大小延遲啟用確認按鈕，以避免誤操作導致的資料遺失。

### 建議用戶採取的保護措施

1. **使用可靠的散熱設備**：普通的散熱風扇難以承受長時間全速運行的損耗，建議選用品質可靠的方案。
2. **合理配置超頻策略**：應以長期高負載穩定運行為目標調整 CPU 與記憶體的超頻參數，把短時爆發性能放在次要位置。
3. **使用不間斷電源（UPS）**：高負載任務運行時突然斷電對硬體極為危險，建議配備 UPS 以爭取手動保存並關機的緩衝時間。
4. **注意電腦所處環境的濕度**：高濕度環境容易造成電氣短路，尤其在高負載、長時間運行的情況下更需注意。

---

## 為什麼不做 Linux 支持 / 為什麼用 WPF

本軟體對 Windows 專有 API 依賴較深，這些 API 構成了核心功能的基礎，因此天然綁定在 Windows 平台上：

1. **WPF 呈現層**：WPF 無官方 Linux 支持
2. **Windows 核心 API（P/Invoke 調用 kernel32.dll）**
   - **CPU Sets**：將編碼進程綁定到指定物理核心，避開超執行緒虛擬核心
   - **NUMA 拓撲**：枚舉並指定編碼器使用的 NUMA 節點，使用戶看到的視覺化與編碼器所見一致
   - **進程枚舉**：編碼監控中的子行程追蹤
   - **電源狀態**：編碼前檢查是否使用市電供電
   - **記憶體資訊**：獲取物理記憶體總量並按 NUMA 節點比例分配估算
3. **psapi.dll**：編碼監控功能的工作集/記憶體壓力統計

這些 API 覆蓋了並行調度、硬體檢測、進程監控、編碼前置檢查等關鍵環節，是跨平台 UI 框架無法替代的。

既然底層已經鎖死在 Windows API 上，選擇 WPF 是最自然的結果——它提供了原生 Windows 桌面集成（包括防止打開溢出畫面窗口的功能）、成熟的 MVVM 數據綁定生態，且無需引入瀏覽器內核或第三方依賴。跨平台框架解決的是 UI 層的移植問題，但無法解決底層 API 的相容，反而會增加一層抽象成本和測試負擔。

綜上所述，最適合其它平台的方案是在該平台上用對應原生技術棧重新實現本項目邏輯。由於已有完整原始碼和 Agent 輔助編程工具，同時為了降低門檻，本項目使用了 Apache 2.0 許可條款，因此重新開發的難度已然降低。

---

## 貢獻者

- i7 14700K 和無引導新手 UX 測試驗證：[Whithost](http://272960162.qzone.qq.com)
- Windows 11 25H2 驗證：[Lofu](https://github.com/Ronifue)
- 項目結構和版本規範化建議、UX 測試驗證：[dtlnor](https://github.com/dtlnor)
