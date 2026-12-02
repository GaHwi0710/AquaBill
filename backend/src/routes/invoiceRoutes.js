const express = require('express');
const { invoiceController: defaultController } = require('../controllers/invoiceController');

function createInvoiceRoutes(controller = defaultController) {
  const router = express.Router();

  router.get('/', controller.list);
  router.get('/customer/:id', controller.getByCustomer);
  router.get('/:id', controller.getById);
  router.post('/preview', controller.preview);
  router.post('/', controller.create);
  router.put('/:id', controller.update);

  return router;
}

module.exports = {
  createInvoiceRoutes,
  invoiceRoutes: createInvoiceRoutes(),
};
