import React from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '@agenttool/shared';

export function Navigation() {
  const { user, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const isActive = (path: string) => location.pathname === path;

  return (
    <nav style={{
      backgroundColor: '#007bff',
      padding: '12px 20px',
      display: 'flex',
      justifyContent: 'space-between',
      alignItems: 'center',
    }}>
      <div style={{ display: 'flex', gap: '20px', alignItems: 'center' }}>
        <Link
          to="/chat"
          style={{
            color: 'white',
            textDecoration: 'none',
            fontWeight: isActive('/chat') ? 'bold' : 'normal',
          }}
        >
          Chat
        </Link>
        <Link
          to="/sessions"
          style={{
            color: 'white',
            textDecoration: 'none',
            fontWeight: isActive('/sessions') ? 'bold' : 'normal',
          }}
        >
          Sessions
        </Link>
        <Link
          to="/settings"
          style={{
            color: 'white',
            textDecoration: 'none',
            fontWeight: isActive('/settings') ? 'bold' : 'normal',
          }}
        >
          Settings
        </Link>
      </div>
      <div style={{ display: 'flex', gap: '12px', alignItems: 'center' }}>
        <span style={{ color: 'white' }}>{user?.displayName}</span>
        <button
          type="button"
          onClick={handleLogout}
          style={{
            padding: '6px 12px',
            backgroundColor: 'white',
            color: '#007bff',
            border: 'none',
            borderRadius: '4px',
            cursor: 'pointer',
          }}
        >
          Logout
        </button>
      </div>
    </nav>
  );
}
