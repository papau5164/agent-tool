# Agent Template Tool — 既有 AI_Tool_ASPDOTNET 可複用元件對照

> 從 AI_Tool_ASPDOTNET 0.0.3.1 可直接移植或需重新設計的元件清單。

---

## 一、可直接複用（Copy & Adapt）

### 1.1 TokenEstimator.cs
- **來源**：`AI_Tool_Agent.Core/Services/TokenEstimator.cs`
- **用途**：CJK 感知的 Token 估算工具
- **複用方式**：直接複製到新專案 Core 層
- **調整**：無依賴，零修改即可使用

### 1.2 LlmModels.cs（核心模型）
- **來源**：`AI_Tool_Agent.Core/Models/LlmModels.cs`
- **包含**：`LlmMessage`, `LlmChatRequest`, `LlmChatResult`, `TokenUsage`
- **複用方式**：複製後擴展
- **調整**：
  - 新增 `SessionId` 欄位
  - 將 `LlmMessage` 對齊 MAF 的 `ChatMessage` 結構
  - 新增 `ToolCall` / `ToolResult` 模型

### 1.3 ChatMemorySettings.cs
- **來源**：`AI_Tool_Agent.Core/Configuration/ChatMemorySettings.cs`
- **用途**：Compaction 配置 POCO
- **複用方式**：複製並擴展
- **調整**：新增 Zone 閾值配置（Yellow 70%、Red 85%）

### 1.4 appsettings.json 結構
- **來源**：`AI_Tool_Agent.Web/appsettings.json`
- **用途**：多 Provider LLM 配置、Agent 路徑、工具設定
- **複用方式**：作為配置 Schema 參考
- **調整**：
  - 改用 `Microsoft.Extensions.AI` 的配置格式
  - 新增 Qdrant、Redis 連線配置
  - 新增 Guardrails 配置區段

### 1.5 Agent YAML 格式
- **來源**：`agents/service-skill/agent.yaml` 等
- **用途**：Agent/Skill 定義格式（decisionPrompt + summaryPrompt）
- **複用方式**：作為新 Skill YAML Schema 的基礎
- **調整**：
  - 新增 `triggers` 區段（關鍵字、意圖模式）
  - 新增 `tools` 區段（MCP 端點定義）
  - 新增 `rag` 區段（Collection 配置）
  - 新增 `constraints` 區段（護欄規則）

### 1.6 LlmService 模式
- **來源**：`AI_Tool_Agent.Web/Services/LlmService.cs`
- **用途**：多 Provider LLM 客戶端抽象
- **複用方式**：作為設計參考，實際改用 `IChatClient`
- **調整**：
  - 原手動 Provider 切換 → 改用 `Microsoft.Extensions.AI` 的 DI Pipeline
  - 保留多 Provider 配置結構
  - 保留模型列表功能

### 1.7 AgentLoaderService
- **來源**：`AI_Tool_Agent.Web/Services/AgentLoaderService.cs`
- **用途**：YAML 載入 + 路徑遍歷防護
- **複用方式**：直接複製，擴展為 Skill Registry 的載入器
- **調整**：
  - 新增熱更新（FileSystemWatcher）
  - 新增 Schema 驗證
  - 新增版本管理

---

## 二、需重新設計（Study & Redesign）

### 2.1 AgentSkillService.cs（核心編排器）
- **來源**：`AI_Tool_Agent.Web/Services/AgentSkillService.cs`（1415 行）
- **問題**：單一檔案承載太多職責
- **新設計**：拆分為獨立服務

```
原 AgentSkillService (1415 行)
  ├── → AgentOrchestrator.cs      (主循環：意圖→決策→執行→摘要)
  ├── → ContextAssemblyEngine.cs  (Context 組裝 + Token 預算)
  ├── → CompactionPipeline.cs     (分層壓縮策略)
  ├── → ToolExecutor.cs           (工具呼叫執行器)
  ├── → SkillRouter.cs            (意圖→Skill 路由)
  └── → SessionManager.cs         (Session 狀態機)
```

### 2.2 Session 持久化
- **現狀**：僅前端 localStorage，無後端持久化
- **新設計**：
  - Redis 熱層（活躍 Session，TTL 1hr）
  - SQL Server 冷層（持久化，JSONB 訊息）
  - Session 狀態機（IDLE → RUNNING → WAIT_TOOL → COMPLETED）
  - Checkpoint 機制（支援分支和回滾）

### 2.3 向量檢索 / RAG
- **現狀**：完全沒有
- **新設計**：
  - Qdrant 向量儲存
  - `Microsoft.Extensions.VectorData` 統一抽象
  - RAG Pipeline：Query → Embedding → Search → Rerank → Inject
  - 記憶寫入：Response → Fact Extract → Embed → Upsert（非同步）

### 2.4 Controller → Minimal API
- **現狀**：傳統 ASP.NET Controller 風格
- **新設計**：Minimal API + Endpoint 分組

```csharp
// 原 Controller
[ApiController]
[Route("api/agent-skill")]
public class AgentSkillController : ControllerBase { ... }

// 新 Minimal API
app.MapGroup("/api")
   .MapSessionEndpoints()
   .MapAgentEndpoints()
   .MapSkillEndpoints()
   .MapConfigEndpoints();
```

### 2.5 前端 SPA
- **現狀**：Vanilla JS ~2200 行（app.js）
- **新設計**：
  - Web → Blazor Components（ChatPanel、AgentOverlay、Canvas）
  - Desktop → Avalonia Views（MVVM）
  - 共用 → Client SDK（API 呼叫、SSE 處理、認證）

---

## 三、可丟棄（不複用）

| 元件 | 理由 |
|------|------|
| 0.0.3.0 的 Abstractions 層 | 過度抽象，12 個介面大部分只有一個實作 |
| 0.0.3.0 的 18 個 Core 服務 | 80% 未被使用 |
| 0.0.3.0 的 7 個 Tool 適配器 | 改用 MCP Tool Server 架構 |
| FileUploadController | 新設計用 Blob Store + 獨立上傳服務 |
| ServiceProxyService | 改用 MCP 包裝外部 API |
| CliToolService | 安全風險，改用沙箱化的 MCP Tool |

---

## 四、移植優先序

```
Phase 1 (Week 1):
  ├── TokenEstimator.cs          → 直接複製
  ├── LlmModels.cs              → 複製 + 擴展
  ├── ChatMemorySettings.cs     → 複製 + 擴展
  └── appsettings.json 結構     → 作為 Schema 參考

Phase 2 (Week 2):
  ├── Agent YAML 格式           → 擴展為新 Skill Schema
  ├── AgentLoaderService        → 擴展為 Skill Registry Loader
  └── LlmService 模式           → 改用 IChatClient Pipeline

Phase 3 (Week 3):
  └── AgentSkillService 模式    → 拆分設計為 6 個獨立服務
```

---

*對照日期：2026-06-07*
