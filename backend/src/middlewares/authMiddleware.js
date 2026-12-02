const jwt = require('jsonwebtoken');
const { getEnvConfig } = require('../config/env');
const { AppError } = require('../utils/apiResponse');

const ALL_ROLES = ['admin', 'staff', 'reader', 'accountant', 'manager'];

/**
 * Verify JWT Bearer token and populate req.user.
 */
function authenticate(req, res, next) {
  try {
    const authHeader = req.headers.authorization || '';
    if (!authHeader.startsWith('Bearer ')) {
      throw new AppError('Vui lòng đăng nhập để tiếp tục', 401, 'UNAUTHORIZED');
    }

    const token = authHeader.slice(7).trim();
    if (!token) {
      throw new AppError('Token xác thực không hợp lệ', 401, 'UNAUTHORIZED');
    }

    const { jwtSecret } = getEnvConfig();
    const decoded = jwt.verify(token, jwtSecret);
    req.user = {
      id: decoded.id,
      username: decoded.username,
      fullName: decoded.fullName,
      role: decoded.role,
      roleLabel: decoded.roleLabel,
    };
    return next();
  } catch (err) {
    if (err instanceof AppError) {
      return next(err);
    }
    if (err.name === 'TokenExpiredError') {
      return next(new AppError('Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại', 401, 'TOKEN_EXPIRED'));
    }
    return next(new AppError('Token xác thực không hợp lệ', 401, 'INVALID_TOKEN'));
  }
}

/**
 * Enforce role-based access control (RBAC) on an endpoint.
 */
function authorize(...allowedRoles) {
  const permitted = allowedRoles.length ? allowedRoles : ALL_ROLES;
  return (req, res, next) => {
    if (!req.user) {
      return next(new AppError('Chưa xác thực người dùng', 401, 'UNAUTHORIZED'));
    }
    if (!permitted.includes(req.user.role)) {
      return next(
        new AppError(
          `Vai trò "${req.user.roleLabel || req.user.role}" không có quyền thực hiện thao tác này`,
          403,
          'FORBIDDEN'
        )
      );
    }
    return next();
  };
}

module.exports = {
  ALL_ROLES,
  authenticate,
  authorize,
};
