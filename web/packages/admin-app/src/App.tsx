import React from 'react';
import { BrowserRouter, Routes, Route } from 'react-router-dom';

const App: React.FC = () => {
  return (
    <BrowserRouter>
      <div className="app">
        <h1>AgentTool Admin App</h1>
        <Routes>
          <Route path="/" element={<div>Dashboard</div>} />
          <Route path="/users" element={<div>Users</div>} />
          <Route path="/llm-providers" element={<div>LLM Providers</div>} />
          <Route path="/skills" element={<div>Skills</div>} />
          <Route path="/sessions" element={<div>Sessions</div>} />
          <Route path="/logs" element={<div>Logs</div>} />
          <Route path="/metrics" element={<div>Metrics</div>} />
        </Routes>
      </div>
    </BrowserRouter>
  );
};

export default App;
