const API_BASE_URL = import.meta.env.VITE_API_URL || '/api';

export class ApiError extends Error {
  constructor(message, status = 500, code = 'API_ERROR', details = null) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = code;
    this.details = details;
  }
}

async function request(path, options = {}) {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 8000);
  const token = localStorage.getItem('aquabill_token');

  if (options.signal) {
    options.signal.addEventListener('abort', () => controller.abort(), { once: true });
  }

  try {
    const response = await fetch(`${API_BASE_URL}${path}`, {
      ...options,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...(options.headers || {}),
      },
      signal: controller.signal,
    });

    let json = null;
    try {
      json = await response.json();
    } catch {
      json = null;
    }

    if (!response.ok) {
      if (response.status === 401 && !path.startsWith('/auth/login')) {
        window.dispatchEvent(new CustomEvent('aquabill:unauthorized'));
      }
      throw new ApiError(
        json?.message || `Yêu cầu thất bại (HTTP ${response.status})`,
        response.status,
        json?.error?.code || 'HTTP_ERROR',
        json?.error?.details || null
      );
    }

    return json;
  } catch (err) {
    if (err instanceof ApiError) throw err;
    if (err.name === 'AbortError') {
      throw new ApiError('Kết nối máy chủ quá thời gian chờ', 408, 'TIMEOUT');
    }
    throw new ApiError('Không thể kết nối tới máy chủ Backend', 0, 'NETWORK_ERROR');
  } finally {
    clearTimeout(timeout);
  }
}

export const authApi = {
  login: (payload) => request('/auth/login', { method: 'POST', body: JSON.stringify(payload) }),
  logout: () => request('/auth/logout', { method: 'POST' }),
  me: () => request('/auth/me'),
};

export const customerApi = {
  list: () => request('/customers'),
  getById: (id) => request(`/customers/${id}`),
  create: (payload) => request('/customers', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/customers/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  deactivate: (id) => request(`/customers/${id}`, { method: 'DELETE' }),
};

export const meterApi = {
  list: () => request('/meters'),
  getById: (id) => request(`/meters/${id}`),
  create: (payload) => request('/meters', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/meters/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  replace: (id, payload) => request(`/meters/${id}/replace`, { method: 'POST', body: JSON.stringify(payload) }),
};

export const readingApi = {
  list: () => request('/readings'),
  create: (payload) => request('/readings', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/readings/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  remove: (id) => request(`/readings/${id}`, { method: 'DELETE' }),
};

export const tariffApi = {
  list: () => request('/tariffs?limit=50'),
  create: (payload) => request('/tariffs', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/tariffs/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  deactivate: (id) => request(`/tariffs/${id}`, { method: 'DELETE' }),
};

export const invoiceApi = {
  list: () => request('/invoices?limit=100'),
  getById: (id) => request(`/invoices/${id}`),
  preview: (payload) => request('/invoices/preview', { method: 'POST', body: JSON.stringify(payload) }),
  create: (payload) => request('/invoices', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/invoices/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
};

export const paymentApi = {
  list: () => request('/payments'),
  create: (payload) => request('/payments', { method: 'POST', body: JSON.stringify(payload) }),
};

export const userApi = {
  list: () => request('/users'),
  create: (payload) => request('/users', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/users/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  resetPassword: (id, newPassword) =>
    request(`/users/${id}/reset-password`, { method: 'POST', body: JSON.stringify({ newPassword }) }),
};

export const reportApi = {
  dashboard: () => request('/reports/dashboard'),
  analytics: (params = {}) => {
    const qs = new URLSearchParams(params).toString();
    return request(`/reports/analytics${qs ? `?${qs}` : ''}`);
  },
};

export const settingsApi = {
  get: () => request('/settings'),
  update: (payload) => request('/settings', { method: 'PUT', body: JSON.stringify(payload) }),
};
