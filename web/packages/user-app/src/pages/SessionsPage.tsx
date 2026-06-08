import React from 'react';
import { useNavigate } from 'react-router-dom';
import { useSessions, formatDate } from '@agenttool/shared';

export function SessionsPage() {
  const { sessions, loading, error, deleteSession } = useSessions();
  const navigate = useNavigate();

  const handleDelete = async (sessionId: string) => {
    if (window.confirm('Are you sure you want to delete this session?')) {
      try {
        await deleteSession(sessionId);
      } catch (err) {
        alert('Failed to delete session');
      }
    }
  };

  if (loading) {
    return (
      <div style={{ padding: '20px', textAlign: 'center' }}>
        Loading sessions...
      </div>
    );
  }

  if (error) {
    return (
      <div style={{ padding: '20px', color: 'red' }}>
        Error: {error}
      </div>
    );
  }

  return (
    <div style={{ maxWidth: '800px', margin: '0 auto', padding: '20px' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '20px' }}>
        <h1>Session History</h1>
        <button
          type="button"
          onClick={() => navigate('/chat')}
          style={{
            padding: '8px 16px',
            backgroundColor: '#007bff',
            color: 'white',
            border: 'none',
            cursor: 'pointer',
          }}
        >
          New Chat
        </button>
      </div>

      {sessions.length === 0 ? (
        <div style={{ textAlign: 'center', color: '#6c757d', marginTop: '100px' }}>
          <h3>No sessions yet</h3>
          <p>Start a new chat to create your first session.</p>
        </div>
      ) : (
        <div>
          {sessions.map((session) => (
            <div
              key={session.id}
              style={{
                padding: '16px',
                marginBottom: '12px',
                backgroundColor: 'white',
                border: '1px solid #ddd',
                borderRadius: '4px',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
              }}
            >
              <div style={{ flex: 1 }}>
                <h3 style={{ margin: '0 0 8px 0' }}>{session.title || 'Untitled Session'}</h3>
                <div style={{ fontSize: '14px', color: '#6c757d' }}>
                  <span>Status: {session.status}</span>
                  <span style={{ margin: '0 12px' }}>•</span>
                  <span>Messages: {session.messages?.length || 0}</span>
                  <span style={{ margin: '0 12px' }}>•</span>
                  <span>Updated: {formatDate(session.updatedAt)}</span>
                </div>
              </div>
              <div style={{ display: 'flex', gap: '8px' }}>
                <button
                  type="button"
                  onClick={() => navigate(`/chat/${session.id}`)}
                  style={{
                    padding: '8px 16px',
                    backgroundColor: '#28a745',
                    color: 'white',
                    border: 'none',
                    cursor: 'pointer',
                  }}
                >
                  Open
                </button>
                <button
                  type="button"
                  onClick={() => handleDelete(session.id)}
                  style={{
                    padding: '8px 16px',
                    backgroundColor: '#dc3545',
                    color: 'white',
                    border: 'none',
                    cursor: 'pointer',
                  }}
                >
                  Delete
                </button>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
