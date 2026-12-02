const express = require('express');
const { tariffController: defaultController } = require('../controllers/tariffController');
const { authenticate, authorize } = require('../middlewares/authMiddleware');

function createTariffRoutes(controller = defaultController, { requireAuth = true } = {}) {
  const router = express.Router();
  const guardRead = requireAuth ? [authenticate] : [];
  const guardWrite = requireAuth ? [authenticate, authorize('admin', 'accountant')] : [];

  router.get('/', ...guardRead, controller.list);
  router.get('/:id', ...guardRead, controller.getById);
  router.post('/', ...guardWrite, controller.create);
  router.put('/:id', ...guardWrite, controller.update);
  router.delete('/:id', ...guardWrite, controller.deactivate);

  return router;
}

module.exports = {
  createTariffRoutes,
  tariffRoutes: createTariffRoutes(),
};
