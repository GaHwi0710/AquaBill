const fs = require('fs');
const path = require('path');
const express = require('express');
const cors = require('cors');
const coreRoutes = require('./routes/coreRoutes');
const { tariffRoutes } = require('./routes/tariffRoutes');
const { invoiceRoutes } = require('./routes/invoiceRoutes');
const errorHandler = require('./middlewares/errorHandler');
const { sendError } = require('./utils/apiResponse');
const { isDbReady } = require('./config/db');

/**
 * Create the unified Express application serving both REST APIs (/api/*)
 * and the built React Frontend (frontend/dist) when available.
 */
function createApp({ customTariffRoutes, customInvoiceRoutes } = {}) {
  const app = express();

  app.use(cors());
  app.use(express.json());

  app.get('/api/health', (req, res) => {
    res.json({
      success: true,
      message: 'AquaBill API is running',
      database: isDbReady() ? 'mysql' : 'in-memory',
    });
  });

  app.use('/api', coreRoutes);
  app.use('/api/tariffs', customTariffRoutes || tariffRoutes);
  app.use('/api/invoices', customInvoiceRoutes || invoiceRoutes);

  app.use('/api', (req, res) => {
    return sendError(res, {
      statusCode: 404,
      message: `Không tìm thấy đường dẫn ${req.method} ${req.originalUrl}`,
      code: 'ROUTE_NOT_FOUND',
    });
  });

  const distPath = path.resolve(__dirname, '../../frontend/dist');
  if (fs.existsSync(distPath)) {
    app.use(express.static(distPath));
    app.get('*', (req, res) => {
      res.sendFile(path.join(distPath, 'index.html'));
    });
  }

  app.use(errorHandler);
  return app;
}

module.exports = {
  createApp,
};
