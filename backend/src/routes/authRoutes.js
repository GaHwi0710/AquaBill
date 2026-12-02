const express = require('express');
const bcrypt = require('bcryptjs');
const jwt = require('jsonwebtoken');
const store = require('../config/memoryStore');
const { isDbReady, getPool } = require('../config/db');
const { getEnvConfig } = require('../config/env');
const { authenticate } = require('../middlewares/authMiddleware');
const { sendSuccess, AppError } = require('../utils/apiResponse');

const router = express.Router();

function buildUserPayload(u) {
  const fullName = u.full_name || u.fullName || 'AquaBill User';
  const initials = fullName
    .split(' ')
    .filter(Boolean)
    .slice(-2)
    .map((s) => s[0].toUpperCase())
    .join('');

  return {
    id: u.id,
    username: u.username,
    fullName,
    email: u.email,
    role: u.role || u.role_code,
    roleLabel: u.role_label || u.role_name || u.role,
    initials: initials || 'AB',
  };
}

router.post('/login', async (req, res, next) => {
  try {
    const { username, password } = req.body || {};
    if (!username || !String(username).trim()) {
      throw new AppError('Tên đăng nhập là bắt buộc', 400, 'VALIDATION_ERROR');
    }
    if (!password || !String(password)) {
      throw new AppError('Mật khẩu là bắt buộc', 400, 'VALIDATION_ERROR');
    }

    const uname = String(username).trim().toLowerCase();
    let userRecord = null;

    if (isDbReady()) {
      const [rows] = await getPool().query(
        `SELECT u.id, u.username, u.password_hash, u.full_name, u.email, u.status,
                r.id AS role_id, r.code AS role, r.name AS role_label
         FROM users u
         INNER JOIN roles r ON r.id = u.role_id
         WHERE LOWER(u.username) = ?
         LIMIT 1`,
        [uname]
      );
      userRecord = rows[0] || null;
    } else {
      userRecord = store.users.find((u) => u.username.toLowerCase() === uname) || null;
    }

    if (!userRecord) {
      throw new AppError('Tên đăng nhập hoặc mật khẩu không chính xác', 401, 'INVALID_CREDENTIALS');
    }

    if (userRecord.status !== 'active') {
      throw new AppError('Tài khoản đã bị khóa hoặc ngừng hoạt động', 403, 'ACCOUNT_INACTIVE');
    }

    const passwordValid = bcrypt.compareSync(String(password), userRecord.password_hash);
    if (!passwordValid) {
      throw new AppError('Tên đăng nhập hoặc mật khẩu không chính xác', 401, 'INVALID_CREDENTIALS');
    }

    const nowStr = new Date().toISOString().slice(0, 16).replace('T', ' ');
    if (isDbReady()) {
      await getPool().query(`UPDATE users SET last_login = NOW() WHERE id = ?`, [userRecord.id]);
    } else {
      userRecord.last_login = nowStr;
    }

    const userPayload = buildUserPayload(userRecord);
    const { jwtSecret, jwtExpiresIn } = getEnvConfig();
    const token = jwt.sign(userPayload, jwtSecret, { expiresIn: jwtExpiresIn });

    return sendSuccess(res, {
      message: 'Đăng nhập thành công',
      data: { token, user: userPayload },
    });
  } catch (err) {
    return next(err);
  }
});

router.post('/logout', authenticate, (req, res) => {
  return sendSuccess(res, { message: 'Đăng xuất thành công' });
});

router.get('/me', authenticate, (req, res) => {
  const fullName = req.user.fullName || '';
  const initials = fullName
    .split(' ')
    .filter(Boolean)
    .slice(-2)
    .map((s) => s[0].toUpperCase())
    .join('');

  return sendSuccess(res, {
    message: 'Lấy thông tin tài khoản thành công',
    data: { ...req.user, initials: initials || 'AB' },
  });
});

module.exports = router;
