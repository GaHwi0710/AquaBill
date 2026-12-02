const express = require('express');
const { invoiceController: defaultController } = require('../controllers/invoiceController');
const { authenticate, authorize } = require('../middlewares/authMiddleware');

function createInvoiceRoutes(controller = defaultController, { requireAuth = true } = {}) {
  const router = express.Router();
  const guardRead = requireAuth ? [authenticate] : [];
  const guardWrite = requireAuth ? [authenticate, authorize('admin', 'accountant')] : [];

  router.get('/', ...guardRead, controller.list);
  router.get('/customer/:id', ...guardRead, controller.getByCustomer);
  router.get('/:id', ...guardRead, controller.getById);
  router.post('/preview', ...guardRead, controller.preview);
  router.post('/', ...guardWrite, controller.create);
  router.put('/:id', ...guardWrite, controller.update);

  return router;
}

module.exports = {
  createInvoiceRoutes,
  invoiceRoutes: createInvoiceRoutes(),
};
