# Agent Template Tool — 開源授權審計

> 此系統作為 IT 顧問工具，會部署於多家客戶環境。所有依賴套件必須通過開源授權審查。
> 審計日期：2026-06-07

---

## 一、審計原則

| 原則 | 說明 |
|------|------|
| **OSI 認可** | 僅使用經 Open Source Initiative 認可的授權 |
| **商業安全** | 部署於客戶環境不觸發 copyleft 义务 |
| **無 SSPL/BSL/RSAL** | 這些不是真正的開源授權，禁止使用 |
| **寬鬆授權優先** | MIT / Apache 2.0 / BSD / PostgreSQL License 優先 |

---

## 二、完整審計表

| # | 套件 | 授權 | OSI 認可 | 商業安全 | 備註 |
|---|------|------|----------|----------|------|
| 1 | **Microsoft Agent Framework / Semantic Kernel** | MIT | ✅ | ✅ | dotnet 生態系核心 |
| 2 | **Microsoft.Extensions.AI** | MIT | ✅ | ✅ | IChatClient 統一抽象 |
| 3 | **Microsoft.Extensions.VectorData** | MIT | ✅ | ✅ | 向量資料庫統一抽象 |
| 4 | **Avalonia 11.3** (核心框架) | MIT | ✅ | ✅ | 付費的是 Accelerate 工具組，框架本身 MIT |
| 5 | **Qdrant** | Apache 2.0 | ✅ | ✅ | 無雙重授權問題 |
| 6 | **NeMo Guardrails** (NVIDIA) | Apache 2.0 | ✅ | ✅ | |
| 7 | **LLM Guard** (Protect AI) | MIT | ✅ | ✅ | 有商用版但 OSS 核心是 MIT |
| 8 | **LLamaSharp** | MIT | ✅ | ✅ | llama.cpp 的 C# 綁定 |
| 9 | **OllamaSharp** | MIT | ✅ | ✅ | |
| 10 | **Serilog** | Apache 2.0 | ✅ | ✅ | |
| 11 | **Blazor / ASP.NET Core** | MIT | ✅ | ✅ | |
| 12 | **PostgreSQL** | PostgreSQL License (BSD 式) | ✅ | ✅ | 最寬鬆的授權之一 |
| 13 | **llama.cpp** | MIT | ✅ | ✅ | |
| 14 | **React** | MIT | ✅ | ✅ | |
| 15 | **Valkey** (Redis 替代) | BSD-3-Clause | ✅ | ✅ | Linux Foundation 治理 |

---

## 三、🔴 標記項目 — 需要替換或注意

### 3.1 Redis → 替換為 Valkey

**問題**：Redis 授權經歷了重大變更：
```
BSD (原始) → RSALv2/SSPLv1 (2024) → 三選一 + AGPLv3 (2025 Redis 8)
```

| Redis 版本 | 授權選項 | OSI 認可 | 風險 |
|-----------|----------|----------|------|
| Redis ≤ 7.2 | BSD-3-Clause | ✅ | 已停更 |
| Redis 7.4 | RSALv2 / SSPLv1 | ❌ | 不可用於商業產品 |
| Redis 8+ | RSALv2 / SSPLv1 / **AGPLv3** | ⚠️ 部分 | AGPLv3 是強 copyleft |

**AGPLv3 的風險**：
- 如果修改 Redis 並以網路服務形式提供給客戶 → 必須公開修改原始碼
- 如果將 Redis 嵌入分發的產品 → 整個作品可能需要 AGPL 發布
- 僅內部使用（不分發）→ 不觸發 copyleft

**決策：使用 Valkey 替代 Redis**

| 比較 | Redis 8 | Valkey |
|------|---------|--------|
| 授權 | AGPLv3 (copyleft) | **BSD-3-Clause** (寬鬆) |
| 治理 | Redis Ltd. | **Linux Foundation** |
| 相容性 | — | Redis 7.2 API 完全相容 |
| 社群 | 分裂 | 活躍（AWS、Google、Oracle 支持） |
| 效能 | 快 | 同等或更快 |
| 遷移成本 | — | **零**（drop-in replacement） |

```yaml
# docker-compose.yml 中的替換
# 原本：
# redis:
#   image: redis:8-alpine

# 替換為：
valkey:
  image: valkey/valkey:8-alpine
  ports:
    - "6379:6379"
```

C# 程式碼無需任何修改 — Valkey 完全相容 Redis 協定。

---

### 3.2 .NET Aspire — DCP 元件為閉源

**問題**：Aspire 主倉庫是 MIT，但 Developer Control Plane (`dcp.exe`) 是閉源二進位檔。

**風險評估**：
- DCP 僅在**開發時**使用（本地編排）
- 生產部署使用產生的 manifests（Bicep/Terraform/K8s），不使用 DCP
- 不可審計、修改或重新分發 DCP

**決策**：可接受。DCP 不進入客戶環境。但記錄此限制。

**替代方案**（如需完全開源）：
- 使用 Docker Compose 替代 Aspire AppHost
- 使用 Tye（已停止維護但開源）
- 直接使用 K8s manifests

---

## 四、授權類型速查 — 禁止使用

| 授權 | 出現位置 | 問題 |
|------|----------|------|
| **SSPL** | MongoDB, Redis (可選) | 提供服務時必須公開所有管理基礎設施原始碼 |
| **RSAL** | Redis (可選) | 限制競爭產品；非 OSI 認可 |
| **BSL** | MariaDB, CockroachDB, 部分 HashiCorp | 延遲開源，限制生產使用 |
| **Commons Clause** | 各種（附加在 Apache/MIT 上） | 添加超出基礎授權的限制 |
| **Elastic License 2.0** | Elasticsearch (2024 前) | 限制託管服務；非 OSI 認可 |

---

## 五、最終結論

| 維度 | 結論 |
|------|------|
| **無問題的套件** | 13/15（MIT / Apache 2.0 / PostgreSQL License / BSD） |
| **已替換** | 1（Redis → Valkey，零遷移成本） |
| **可接受的閉源** | 1（.NET Aspire DCP，僅開發環境） |
| **阻擋項** | 無 |

**所有生產環境依賴均為 OSI 認可的寬鬆授權，可安全部署於任何客戶環境。**

---

*審計日期：2026-06-07*
