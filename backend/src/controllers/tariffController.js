const { tariffService: defaultTariffService } = require('../services/tariffService');
const { sendSuccess } = require('../utils/apiResponse');

function createTariffController(service = defaultTariffService) {
  return {
    async list(req, res, next) {
      try {
        const { items, meta } = await service.listTariffs(req.query);
        return sendSuccess(res, {
          message: 'Lấy danh sách biểu giá nước thành công',
          data: items,
          meta,
        });
      } catch (err) {
        return next(err);
      }
    },

    async getById(req, res, next) {
      try {
        const data = await service.getTariffById(req.params.id);
        return sendSuccess(res, {
          message: 'Lấy chi tiết biểu giá nước thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async create(req, res, next) {
      try {
        const data = await service.createTariff(req.body);
        return sendSuccess(res, {
          statusCode: 201,
          message: 'Tạo biểu giá nước thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async update(req, res, next) {
      try {
        const data = await service.updateTariff(req.params.id, req.body);
        return sendSuccess(res, {
          message: 'Cập nhật biểu giá nước thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async deactivate(req, res, next) {
      try {
        const data = await service.deactivateTariff(req.params.id);
        return sendSuccess(res, {
          message: 'Ngừng áp dụng biểu giá nước thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },
  };
}

module.exports = {
  createTariffController,
  tariffController: createTariffController(),
};
