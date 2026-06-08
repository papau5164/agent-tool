# Agent Template Tool — 三大場景詳細設計

> 每個場景的 Skill 組合、RAG 策略、工具鏈、人機協作模式。

---

## 場景一：Infra 監控 Agent

### 目標

Infra 人員透過自然語言查詢，快速了解主機狀況。Agent 串接 ELK、Grafana、自研發程式（皆以 API 形式），產出客製化報告。

### 人機協作模式：**HOTL（監督型）**

Agent 持續運行，Infra 人員監控儀表板。異常時 Agent 主動推送，人員決定是否深入調查。

### Skill 組合

| Skill ID | 名稱 | 類型 | 功能 |
|----------|------|------|------|
| `elk-query` | ELK 日誌查詢 | MCP Tool Server | 包裝 Elasticsearch API，支援時間範圍、關鍵字、Severity 過濾 |
| `grafana-snapshot` | Grafana 快照 | API Adapter | 取得 Grafana Dashboard 快照（圖片 + JSON 數據） |
| `host-metrics` | 主機指標收集 | API Adapter | 呼叫自研發程式 API，取得 CPU/Memory/Disk/Network |
| `report-generator` | 報告產生器 | Skill (內建) | 將多源數據整合為結構化 HTML/Markdown 報告 |
| `alert-correlator` | 告警關聯分析 | Skill (RAG) | 從歷史 Runbook 和過去報告中找相似案例 |

### RAG 策略

```
Collections:
  ├── infra-runbooks       → SOP 文件、故障排除手冊
  ├── past-reports         → 過去產出的狀況報告（含決策記錄）
  └── alert-history        → 歷史告警 + 處理結果

檢索模式：
  - 用戶查詢 → 意圖識別 → 決定需要哪些 Collection
  - 告警場景：先搜 alert-history 找相似案例 → 再搜 runbooks 找 SOP
  - 報告場景：先搜 past-reports 找範本 → 再拉即時數據填充
```

### 工具鏈

```
用戶: "幫我看看 web-server-01 最近一小時的狀況"

Agent 思考鏈：
  1. 意圖識別 → 主機狀況查詢
  2. 路由到 Skill: host-metrics + elk-query + grafana-snapshot
  
  3. Tool Call: host-metrics
     → GET /api/hosts/web-server-01/metrics?range=1h
     → { cpu: 78%, mem: 82%, disk: 45%, network: 120Mbps }
  
  4. Tool Call: elk-query  
     → POST /api/elk/search
     → { index: "app-logs", query: "host:web-server-01 AND level:error", range: "1h" }
     → { hits: 23, top_errors: ["ConnectionTimeout x15", "OOM x8"] }
  
  5. Tool Call: grafana-snapshot
     → GET /api/grafana/dashboards/web-server-01/snapshot
     → { panels: [cpu_timeseries, memory_gauge, error_rate] }
  
  6. RAG: alert-correlator
     → 向量搜尋 past-reports: "web-server CPU high + OOM"
     → 找到 3 份相似報告，最近一份建議 "檢查 JVM heap 配置"
  
  7. 報告生成
     → 整合所有數據 → 結構化報告
```

### 報告輸出範例

```markdown
# 主機狀況報告 — web-server-01
## 時間範圍：2026-06-07 14:00 ~ 15:00

### 摘要
⚠️ CPU 使用率偏高 (78%)，記憶體接近上限 (82%)。
過去一小時有 23 筆錯誤日誌，主要為連線逾時 (15) 和 OOM (8)。

### 指標趨勢
[CPU 趨勢圖] [記憶體趨勢圖] [錯誤率趨勢圖]

### 錯誤分析
| 錯誤類型 | 次數 | 首次出現 | 趨勢 |
|----------|------|----------|------|
| ConnectionTimeout | 15 | 14:12 | ↗ 上升中 |
| OutOfMemoryError | 8 | 14:30 | → 穩定 |

### 歷史案例參考
📋 2026-05-28 相似案例：CPU 高 + OOM 組合
   根因：JVM heap 配置不足（-Xmx2g → -Xmx4g 後解決）
   建議：檢查 web-server-01 的 JVM 參數

### 建議動作
1. [高優先] 檢查 JVM heap 配置（參考歷史案例）
2. [中優先] 排查 ConnectionTimeout 來源（可能下游服務延遲）
3. [低優先] 評估是否需要水平擴展
```

### 護欄配置

```yaml
constraints:
  # 唯讀操作 — 不允許修改任何基礎設施
  allowed_operations: [read, query, snapshot]
  forbidden_operations: [write, delete, modify, restart]
  
  # 敏感資訊過濾
  pii_redaction:
    - ip_addresses: partial_mask  # 192.168.1.*** 
    - hostnames: keep
    - credentials: full_mask
  
  # 查詢範圍限制
  max_time_range: 24h
  max_result_size: 10MB
```

---

## 場景二：市場交易 Agent

### 目標

交易專員使用 Agent 分析各標的的勝率。Agent 整合常見技術指標與專員自訂指標，進行評估與回測。

### 人機協作模式：**HITL（參與型）**

Agent 提供分析結果，交易決策需專員確認。高風險操作（如實際下單）必須人工批准。

### Skill 組合

| Skill ID | 名稱 | 類型 | 功能 |
|----------|------|------|------|
| `market-data` | 市場數據 | MCP Tool Server | 取得即時/歷史行情（價格、成交量、Order Book） |
| `indicator-engine` | 指標計算引擎 | Skill (內建) | 計算常見指標（MA/RSI/MACD/BB）+ 自訂指標 |
| `backtest-runner` | 回測執行器 | API Adapter | 提交回測任務、取得回測結果（勝率、Sharpe、MDD） |
| `signal-scanner` | 訊號掃描器 | Skill (RAG) | 掃描多標的，找出符合條件的交易訊號 |
| `position-advisor` | 部位建議器 | Skill (內建) | 基於風險管理規則建議部位大小 |

### 自訂指標機制

```yaml
# 交易專員可自行定義指標（YAML 格式）
custom_indicators:
  - id: my-momentum-score
    name: 自訂動量分數
    description: 結合 RSI、成交量變化率、價格突破的綜合評分
    parameters:
      - name: rsi_period
        default: 14
      - name: volume_ma_period
        default: 20
      - name: breakout_lookback
        default: 50
    formula: |
      rsi_score = normalize(RSI(close, rsi_period), 30, 70)
      vol_change = (volume - SMA(volume, volume_ma_period)) / SMA(volume, volume_ma_period)
      breakout = (close - MAX(high, breakout_lookback)) / MAX(high, breakout_lookback)
      score = 0.4 * rsi_score + 0.3 * vol_change + 0.3 * breakout
    output:
      type: float
      range: [-1, 1]  # -1 極度看空, +1 極度看多
```

### RAG 策略

```
Collections:
  ├── trading-strategies   → 交易策略文件、研究報告
  ├── backtest-results     → 歷史回測結果（含參數、績效指標）
  └── market-analysis      → 市場分析報告、總經數據

檢索模式：
  - 策略評估：搜 trading-strategies 找相似策略的歷史表現
  - 標的分析：搜 market-analysis 找該標的/產業的近期分析
  - 參數優化：搜 backtest-results 找同策略不同參數的績效比較
```

### 工具鏈

```
用戶: "評估台積電(2330)用我的動量指標，回測最近一年"

Agent 思考鏈：
  1. 意圖識別 → 標的分析 + 回測
  2. 路由到 Skill: market-data + indicator-engine + backtest-runner
  
  3. Tool Call: market-data
     → 取得 2330 最近一年日線數據
     → { ohlcv: [...], volume: [...] }
  
  4. Tool Call: indicator-engine
     → 計算自訂動量分數 + 常見指標
     → { my_momentum: [...], RSI_14: [...], MACD: {...}, BB: {...} }
  
  5. Tool Call: backtest-runner
     → 提交回測任務
     → { strategy: "momentum_score > 0.3 → buy, < -0.3 → sell",
         params: { rsi_period: 14, volume_ma: 20, breakout: 50 },
         period: "2025-06-01 ~ 2026-06-01" }
     → { win_rate: 62.3%, sharpe: 1.45, max_drawdown: -12.8%,
         total_return: 28.5%, trade_count: 47 }
  
  6. RAG: 搜尋相似策略歷史
     → 找到 5 個使用動量類指標的回測結果
     → 比較：我的策略 Sharpe 1.45 vs 平均 0.92
  
  7. 分析報告生成
```

### 報告輸出範例

```markdown
# 交易評估報告 — 台積電 (2330)
## 策略：自訂動量分數 | 回測期間：2025-06 ~ 2026-06

### 績效摘要
| 指標 | 數值 | 評價 |
|------|------|------|
| 勝率 | 62.3% | ✅ 良好 |
| Sharpe Ratio | 1.45 | ✅ 優秀 (>1.0) |
| 最大回撤 | -12.8% | ⚠️ 中等 |
| 總報酬 | 28.5% | ✅ 優於大盤 |
| 交易次數 | 47 | ✅ 足夠樣本 |

### 指標訊號時間軸
[動量分數 vs 價格走勢圖]
[買賣點標記圖]

### 與歷史策略比較
| 策略 | Sharpe | 勝率 | MDD |
|------|--------|------|-----|
| **本策略** | **1.45** | **62.3%** | -12.8% |
| 純 RSI 策略 | 0.82 | 54.1% | -18.3% |
| 純 MACD 策略 | 0.95 | 57.2% | -15.1% |
| 動量+均線 | 1.12 | 59.8% | -14.2% |

### 風險提示
⚠️ 回測不等於未來表現。建議：
1. 先用模擬盤驗證 1-2 個月
2. 單筆部位不超過總資金 5%
3. 設定停損 -8%（低於 MDD 的一半）
```

### 護欄配置

```yaml
constraints:
  # 交易操作需人工批准
  require_approval_for: [place_order, modify_position, cancel_order]
  
  # 風險管理規則
  risk_limits:
    max_position_size: 5%          # 單筆不超過總資金 5%
    max_daily_loss: 2%             # 日虧損上限 2%
    max_correlation: 0.7           # 持倉相關性上限
    min_backtest_trades: 30        # 回測最少交易次數
    
  # 禁止的操作
  forbidden_operations: [auto_trade, leverage_above_2x]
  
  # 免責聲明
  mandatory_disclaimer: true       # 每份報告附加投資風險聲明
```

---

## 場景三：製程分析 Agent

### 目標

協助製程工程師收集資料、模擬資料、評估製程參數。

### 人機協作模式：**委派型**

設定目標後，Agent 自主執行資料收集和初步分析。工程師審核最終結果並決定製程調整。

### Skill 組合

| Skill ID | 名稱 | 類型 | 功能 |
|----------|------|------|------|
| `data-collector` | 製程數據收集 | MCP Tool Server | 從 SCADA/MES/感測器 API 收集製程數據 |
| `data-validator` | 數據品質驗證 | Skill (內建) | 檢查缺值、異常值、時間對齊、感測器漂移 |
| `simulator` | 製程模擬器 | API Adapter | 提交模擬參數、取得模擬結果（良率、CPK 等） |
| `statistical-analysis` | 統計分析 | Skill (內建) | SPC、DOE、迴歸分析、變異數分析 |
| `process-evaluator` | 製程評估器 | Skill (RAG) | 綜合分析產出評估報告，參考歷史製程知識 |

### RAG 策略

```
Collections:
  ├── process-recipes      → 製程配方、參數規範、操作手冊
  ├── quality-records      → 歷史品質記錄（良率、CPK、不良分析）
  ├── experiment-results   → DOE 實驗結果、參數優化記錄
  └── failure-analysis     → 失效分析報告、根因分析

檢索模式：
  - 參數優化：搜 experiment-results 找相似製程的最佳參數組合
  - 異常診斷：搜 failure-analysis 找相似異常模式的根因
  - 製程設定：搜 process-recipes 找標準配方和容許範圍
```

### 工具鏈

```
用戶: "收集 Lot-20260607-A 的蝕刻站數據，評估 CPK，
      如果 CPK < 1.33 就模擬調整氣體流量 +5% 的效果"

Agent 思考鏈：
  1. 意圖識別 → 數據收集 + 評估 + 條件模擬
  2. 路由到 Skill: data-collector + data-validator + 
                   statistical-analysis + simulator
  
  3. Tool Call: data-collector
     → 從 MES 取得 Lot 資訊
     → 從 SCADA 取得蝕刻站感測器數據
     → { lot: "20260607-A", station: "ETCH-03",
         params: { gas_flow: 150 sccm, pressure: 50 mTorr,
                   power: 800W, time: 45s },
         measurements: [厚度1, 厚度2, ..., 厚度25] }
  
  4. Tool Call: data-validator
     → 檢查數據品質
     → { missing: 0, outliers: 1 (sensor drift?), 
         time_aligned: true, quality_score: 0.95 }
  
  5. Tool Call: statistical-analysis (CPK)
     → 計算製程能力指標
     → { CPK: 1.18, CP: 1.35, mean: 102.3nm,
         std: 2.1nm, spec: [95, 110]nm }
     → ⚠️ CPK 1.18 < 1.33 門檻
  
  6. 條件觸發：CPK < 1.33 → 執行模擬
  
  7. Tool Call: simulator
     → 提交模擬：氣體流量 150 → 157.5 sccm (+5%)
     → { predicted_CPK: 1.42, predicted_yield: 97.8%,
         side_effects: ["etch_rate +3%", "uniformity -0.5%"] }
  
  8. RAG: process-evaluator
     → 搜尋 experiment-results: "ETCH gas_flow adjustment"
     → 找到 3 筆歷史實驗：+5% gas_flow 平均 CPK 提升 0.22
  
  9. 評估報告生成
```

### 報告輸出範例

```markdown
# 製程評估報告 — Lot-20260607-A / 蝕刻站 ETCH-03
## 日期：2026-06-07

### 數據品質
✅ 品質分數 0.95（1 筆疑似感測器漂移，已標記）

### 製程能力評估
| 指標 | 數值 | 狀態 |
|------|------|------|
| CPK | 1.18 | ⚠️ 低於 1.33 門檻 |
| CP | 1.35 | ✅ 製程潛力足夠 |
| 均值 | 102.3 nm | 偏上限 (規格 95-110) |
| 標準差 | 2.1 nm | — |

**診斷**：CP 足夠但 CPK 不足 → 均值偏移問題（非變異過大）

### 模擬結果：氣體流量 +5%
| 指標 | 當前 | 模擬後 | 變化 |
|------|------|--------|------|
| CPK | 1.18 | 1.42 | +0.24 ✅ |
| 預估良率 | 95.2% | 97.8% | +2.6% |
| 蝕刻速率 | 基準 | +3% | ⚠️ 需確認 |
| 均勻性 | 基準 | -0.5% | ⚠️ 輕微下降 |

### 歷史驗證
📋 過去 3 筆相似調整記錄：
  - 2026-03-15: gas_flow +5% → CPK 1.12→1.38 ✅
  - 2026-04-22: gas_flow +5% → CPK 1.05→1.25 ✅
  - 2026-05-10: gas_flow +5% → CPK 1.22→1.41 ✅
  平均 CPK 提升：+0.22

### 建議
1. [建議執行] 調整氣體流量至 157.5 sccm
2. [配套措施] 調整後前 3 批加強監控蝕刻速率和均勻性
3. [注意] 若均勻性下降超過 1%，需回退並嘗試 +3% 方案
```

### 護欄配置

```yaml
constraints:
  # 製程參數修改需人工批准
  require_approval_for: [change_recipe, modify_params, stop_lot]
  
  # 模擬範圍限制
  simulation_limits:
    max_param_change: 10%          # 單次模擬參數變動不超過 10%
    allowed_params: [gas_flow, pressure, power, time]
    forbidden_params: [temperature] # 溫度需實體實驗驗證
    
  # 數據存取範圍
  data_access:
    allowed_stations: [ETCH-01, ETCH-02, ETCH-03]
    max_time_range: 90d
    require_lot_authorization: true
```

---

## 場景比較總結

| 維度 | Infra 監控 | 市場交易 | 製程分析 |
|------|-----------|----------|----------|
| **人機模式** | HOTL（監督） | HITL（參與） | 委派 |
| **即時性** | 高（秒級） | 中（分鐘級） | 低（批次） |
| **RAG 重點** | Runbook + 歷史報告 | 策略 + 回測結果 | 配方 + 實驗記錄 |
| **護欄重點** | 唯讀限制 | 風險管理 + 免責 | 參數變動限制 |
| **輸出形式** | 狀況報告 + 告警 | 評估報告 + 訊號 | 評估報告 + 建議 |
| **工具數量** | 5 | 5 | 5 |
| **LLM 呼叫/次** | 3-4 | 2-3 | 3-5 |
| **複雜度** | 中 | 高（金融合規） | 高（領域知識） |

---

*場景設計日期：2026-06-07*
