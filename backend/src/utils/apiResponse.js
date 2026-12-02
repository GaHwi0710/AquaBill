/**
 * Custom application error carrying HTTP status code and structured error details.
 */
class AppError extends Error {
  constructor(message, statusCode = 400, code = 'BAD_REQUEST', details = null) {
    super(message);
    this.name = 'AppError';
    this.statusCode = statusCode;
    this.code = code;
    this.details = details;
  }
}

/**
 * Send a standardized success JSON response.
 */
function sendSuccess(res, { statusCode = 200, message = 'Thành công', data = null, meta = undefined } = {}) {
  const payload = {
    success: true,
    message,
    data,
  };
  if (meta !== undefined) {
    payload.meta = meta;
  }
  return res.status(statusCode).json(payload);
}

/**
 * Send a standardized error JSON response.
 */
function sendError(res, { statusCode = 500, message = 'Lỗi hệ thống', code = 'INTERNAL_ERROR', details = null } = {}) {
  const errorObj = { code };
  if (details !== null) {
    errorObj.details = details;
  }
  return res.status(statusCode).json({
    success: false,
    message,
    error: errorObj,
  });
}

module.exports = {
  AppError,
  sendSuccess,
  sendError,
};
