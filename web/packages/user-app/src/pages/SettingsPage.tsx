import React from 'react';
import { useAuth } from '@agenttool/shared';

export function SettingsPage() {
  const { user, logout } = useAuth();

  return (
    <div style={{ maxWidth: '600px', margin: '0 auto', padding: '20px' }}>
      <h1>Settings</h1>

      <div style={{ marginBottom: '32px' }}>
        <h2>Profile</h2>
        <div style={{ padding: '16px', backgroundColor: '#f8f9fa', borderRadius: '4px' }}>
          <div style={{ marginBottom: '12px' }}>
            <strong>Name:</strong> {user?.displayName}
          </div>
          <div style={{ marginBottom: '12px' }}>
            <strong>Email:</strong> {user?.email}
          </div>
          <div style={{ marginBottom: '12px' }}>
            <strong>Role:</strong> {user?.role}
          </div>
        </div>
      </div>

      <div style={{ marginBottom: '32px' }}>
        <h2>Preferences</h2>
        <div style={{ padding: '16px', backgroundColor: '#f8f9fa', borderRadius: '4px' }}>
          <p style={{ color: '#6c757d' }}>
            LLM provider and model preferences will be available in a future update.
          </p>
        </div>
      </div>

      <div>
        <h2>Account</h2>
        <button
          type="button"
          onClick={logout}
          style={{
            padding: '12px 24px',
            backgroundColor: '#dc3545',
            color: 'white',
            border: 'none',
            cursor: 'pointer',
          }}
        >
          Logout
        </button>
      </div>
    </div>
  );
}
