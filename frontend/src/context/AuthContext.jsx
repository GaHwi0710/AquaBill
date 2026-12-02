import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { authApi } from '../services/api';

const AuthContext = createContext(null);

const STORAGE_KEY = 'aquabill_user';
const TOKEN_KEY = 'aquabill_token';

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      const token = localStorage.getItem(TOKEN_KEY);
      return saved && token ? JSON.parse(saved) : null;
    } catch {
      return null;
    }
  });
  const [verifying, setVerifying] = useState(() => Boolean(localStorage.getItem(TOKEN_KEY)));

  const logout = useCallback(() => {
    localStorage.removeItem(STORAGE_KEY);
    localStorage.removeItem(TOKEN_KEY);
    setUser(null);
  }, []);

  useEffect(() => {
    const token = localStorage.getItem(TOKEN_KEY);
    if (!token) {
      setVerifying(false);
      return undefined;
    }

    let active = true;
    authApi
      .me()
      .then((res) => {
        if (active && res?.data) {
          localStorage.setItem(STORAGE_KEY, JSON.stringify(res.data));
          setUser(res.data);
        }
      })
      .catch(() => {
        if (active) logout();
      })
      .finally(() => {
        if (active) setVerifying(false);
      });

    return () => {
      active = false;
    };
  }, [logout]);

  useEffect(() => {
    const onUnauthorized = () => logout();
    window.addEventListener('aquabill:unauthorized', onUnauthorized);
    return () => window.removeEventListener('aquabill:unauthorized', onUnauthorized);
  }, [logout]);

  const login = async ({ username, password }) => {
    const res = await authApi.login({ username, password });
    const token = res?.data?.token;
    const profile = res?.data?.user;
    if (!token || !profile) {
      throw new Error('Phản hồi đăng nhập không hợp lệ');
    }
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(profile));
    setUser(profile);
    return profile;
  };

  return (
    <AuthContext.Provider value={{ user, isAuthenticated: Boolean(user), verifying, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
