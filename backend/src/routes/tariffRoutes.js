const express = require('express');
const { tariffController: defaultController } = require('../controllers/tariffController');

function createTariffRoutes(controller = defaultController) {
  const router = express.Router();

  router.get('/', controller.list);
  router.get('/:id', controller.getById);
  router.post('/', controller.create);
  router.put('/:id', controller.update);
  router.delete('/:id', controller.deactivate);

  return router;
}

module.exports = {
  createTariffRoutes,
  tariffRoutes: createTariffRoutes(),
};
