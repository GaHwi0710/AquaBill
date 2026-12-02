const { AppError, sendError } = require('../utils/apiResponse');

/**
 * Express global error handling middleware.
 */
function errorHandler(err, req, res, next) {
  if (err instanceof AppError) {
    return sendError(res, {
      statusCode: err.statusCode,
      message: err.message,
      code: err.code,
      details: err.details,
    });
  }

  // Handle malformed JSON body
  if (err instanceof SyntaxError && err.status === 400 && 'body' in err) {
    return sendError(res, {
      statusCode: 400,
      message: 'Dữ liệu JSON không hợp lệ',
      code: 'INVALID_JSON',
    });
  }

  console.error('[Unhandled Error]', err);
  return sendError(res, {
    statusCode: 500,
    message: 'Lỗi máy chủ nội bộ',
    code: 'INTERNAL_ERROR',
  });
}

module.exports = errorHandler;
