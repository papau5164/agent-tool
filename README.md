# Agent Template Tool — 專案總覽

## 專案定位

IT 顧問用的 **Agent 模板工具平台**，協助分析評估各團隊/部門既有系統中導入客製化 Agent 的可行性與架構方案。

## 核心架構本體

| 子系統 | 功能 |
|--------|------|
| **LLM 串接層** | 多 Provider 動態發現（OpenAI / Anthropic / Gemini / Ollama / 自訂 API）、統一 IChatClient 介面、UI 動態切換 |
| **記憶存取架構** | System Prompt 版本管理、上下文評估與壓縮、歷史 Session 調度、技能索引引擎 |
| **Skill 系統** | 動態註冊、MCP 協定、YAML 定義、RAG 整合 |
| **限制 Harness** | 輸入/輸出護欄、PII 偵測、Prompt Injection 防護、合規審計 |

## 目標場景

1. **Infra 監控 Agent** — ELK / Grafana / 自研發程式 API → Skill + RAG → 客製化主機狀況報告
2. **市場交易 Agent** — 交易工具 API → 常見指標 + 自訂指標 → 勝率評估與回測
3. **製程分析 Agent** — 資料收集 → 模擬 → 製程評估

## 系統架構

```
User App (React :80)    ←→  ASP.NET Core API  ←→  Avalonia Desktop
Admin App (React :8080) ←↗  (RBAC + MAF)
```

## 權限系統

5 級角色分層，後端 RBAC 為最終防線：

| 角色 | 權限範圍 |
|------|----------|
| **User** | 對話、個人 Session |
| **PowerUser** | + 個人 Skill、LLM 偏好 |
| **Admin** | + 用戶管理、全域 LLM、Log、所有人 Session |
| **SkillDeveloper** | + 全域 Skill/MCP、Prompt Registry |
| **DevOps** | + 部署/重啟、Debug、系統健康 |

## 語言優先序

**C# > JS > Py**

## 核心原則

- **開源優先**：所有生產依賴均為 OSI 認可授權（詳見 `OPEN_SOURCE_AUDIT.md`）
- **動態發現**：LLM Provider 透過 API 自動發現可用模型，UI 動態新增/切換/刪除
- **Config 驅動**：資料庫、向量儲存、容器 Runtime 皆可透過設定檔切換，無需改碼
- **抽象化設計**：統一介面隔離具體實作，支援自訂 LLM API 和多種 RDBMS
- **Podman 優先**：Rootless 預設、免費、systemd 整合，適合企業客戶部署
- **雙 UI + RBAC**：User App（純淨對話）+ Admin App（維運工具），後端角色權限控制

## 文件索引

| 文件 | 內容 |
|------|------|
| `PLAN.md` | **實作規劃**：Phase 分解、任務拆分、依賴關係、里程碑、估時 |
| `ANALYSIS.md` | 完整分析報告：架構評估、技術選型、場景映射 |
| `ARCHITECTURE.md` | 系統架構設計：分層圖、子系統互動、資料流、RBAC |
| `STACK_DECISION.md` | 技術棧決策矩陣：框架比較、取捨理由（v3 RBAC + 雙 UI） |
| `SCENARIOS.md` | 三大場景詳細設計：Infra / Trading / Manufacturing |
| `REUSE_MAP.md` | 既有 AI_Tool_ASPDOTNET 可複用元件對照 |
| `OPEN_SOURCE_AUDIT.md` | 開源授權審計：15 個套件授權驗證 |

---
*建立日期：2026-06-07*
