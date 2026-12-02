const express = require('express');
const cors = require('cors');
const { tariffRoutes } = require('./routes/tariffRoutes');
const { invoiceRoutes } = require('./routes/invoiceRoutes');
const errorHandler = require('./middlewares/errorHandler');
const { sendError } = require('./utils/apiResponse');

/**
 * Create the Express application with optional custom route instances (for integration testing).
 */
function createApp({ customTariffRoutes, customInvoiceRoutes } = {}) {
  const app = express();

  app.use(cors());
  app.use(express.json());

  app.get('/api/health', (req, res) => {
    res.json({ success: true, message: 'AquaBill API is running' });
  });

  app.use('/api/tariffs', customTariffRoutes || tariffRoutes);
  app.use('/api/invoices', customInvoiceRoutes || invoiceRoutes);

  app.use((req, res) => {
    return sendError(res, {
      statusCode: 404,
      message: `Không tìm thấy đường dẫn ${req.method} ${req.originalUrl}`,
      code: 'ROUTE_NOT_FOUND',
    });
  });

  app.use(errorHandler);
  return app;
}

module.exports = {
  createApp,
};
