import React, { createContext, useContext, useState } from 'react';
import { authApi } from '../services/api';

const AuthContext = createContext(null);

const STORAGE_KEY = 'aquabill_user';
const TOKEN_KEY = 'aquabill_token';

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      return saved ? JSON.parse(saved) : null;
    } catch {
      return null;
    }
  });

  const login = async ({ username, password }) => {
    let profile = {
      username: username || 'kieugiahuy',
      fullName: username === 'admin' ? 'Ngô Gia Huy' : 'Kiều Gia Huy',
      roleLabel: username === 'admin' ? 'Quản trị viên' : 'Phó phụ trách kỹ thuật / Kế toán',
      initials: username === 'admin' ? 'NH' : 'KH',
    };
    try {
      const res = await authApi.login({ username, password });
      if (res?.data?.user) {
        profile = res.data.user;
      }
      if (res?.data?.token) {
        localStorage.setItem(TOKEN_KEY, res.data.token);
      }
    } catch {
      // Fallback if backend is offline
    }
    localStorage.setItem(STORAGE_KEY, JSON.stringify(profile));
    setUser(profile);
  };

  const logout = () => {
    localStorage.removeItem(STORAGE_KEY);
    localStorage.removeItem(TOKEN_KEY);
    setUser(null);
  };

  return (
    <AuthContext.Provider value={{ user, isAuthenticated: Boolean(user), login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
