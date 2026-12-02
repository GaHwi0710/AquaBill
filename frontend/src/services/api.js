const API_BASE_URL = import.meta.env.VITE_API_URL || '/api';

async function request(path, options = {}) {
  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 4000);
  const token = localStorage.getItem('aquabill_token');

  try {
    const response = await fetch(`${API_BASE_URL}${path}`, {
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...(options.headers || {}),
      },
      signal: controller.signal,
      ...options,
    });
    const json = await response.json();
    if (!response.ok) {
      throw new Error(json.message || 'Yêu cầu API thất bại');
    }
    return json;
  } finally {
    clearTimeout(timeout);
  }
}

export const authApi = {
  login: (payload) => request('/auth/login', { method: 'POST', body: JSON.stringify(payload) }),
};

export const customerApi = {
  list: () => request('/customers'),
  create: (payload) => request('/customers', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/customers/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
};

export const meterApi = {
  list: () => request('/meters'),
  create: (payload) => request('/meters', { method: 'POST', body: JSON.stringify(payload) }),
  update: (id, payload) => request(`/meters/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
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
  deactivate: (id) => request(`/tariffs/${id}`, { method: 'DELETE' }),
};

export const invoiceApi = {
  list: () => request('/invoices?limit=50'),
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
};

export const reportApi = {
  dashboard: () => request('/reports/dashboard'),
};
