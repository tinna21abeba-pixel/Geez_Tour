import { createContext, useContext, useEffect, useState } from 'react';
import { apiClient, authStorage } from '../../services/apiClient';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [auth, setAuth] = useState(() => authStorage.get());
  const [isLoading, setIsLoading] = useState(() => Boolean(authStorage.get()?.accessToken));

  useEffect(() => {
    return authStorage.subscribe((nextAuth) => {
      setAuth(nextAuth);
    });
  }, []);

  useEffect(() => {
    let active = true;
    const stored = authStorage.get();

    if (!stored?.accessToken) {
      setIsLoading(false);
      return undefined;
    }

    apiClient
      .get('/users/me')
      .then((user) => {
        if (!active) {
          return;
        }
        const latest = authStorage.get();
        if (latest) {
          authStorage.set({ ...latest, user });
        }
      })
      .catch(() => {
        if (active) {
          authStorage.clear();
        }
      })
      .finally(() => {
        if (active) {
          setIsLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  async function login(credentials) {
    const data = await apiClient.post('/auth/login', credentials);
    authStorage.set(data);
    return data;
  }

  async function register(payload) {
    const data = await apiClient.post('/auth/register', payload);
    authStorage.set(data);
    return data;
  }

  async function logout() {
    const current = authStorage.get();
    try {
      if (current?.refreshToken) {
        await apiClient.post('/auth/logout', { refreshToken: current.refreshToken });
      }
    } finally {
      authStorage.clear();
    }
  }

  function hasRole(...roles) {
    const userRoles = auth?.user?.roles || [];
    return roles.some((role) => userRoles.includes(role));
  }

  const value = {
    user: auth?.user || null,
    accessToken: auth?.accessToken || null,
    isAuthenticated: Boolean(auth?.accessToken && auth?.user),
    isLoading,
    hasRole,
    login,
    register,
    logout
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
}
