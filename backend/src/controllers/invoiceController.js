const { invoiceService: defaultInvoiceService } = require('../services/invoiceService');
const { sendSuccess } = require('../utils/apiResponse');

function createInvoiceController(service = defaultInvoiceService) {
  return {
    async list(req, res, next) {
      try {
        const { items, meta } = await service.listInvoices(req.query);
        return sendSuccess(res, {
          message: 'Lấy danh sách hóa đơn thành công',
          data: items,
          meta,
        });
      } catch (err) {
        return next(err);
      }
    },

    async getById(req, res, next) {
      try {
        const data = await service.getInvoiceById(req.params.id);
        return sendSuccess(res, {
          message: 'Lấy chi tiết hóa đơn thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async getByCustomer(req, res, next) {
      try {
        const data = await service.getInvoicesByCustomer(req.params.id);
        return sendSuccess(res, {
          message: 'Lấy danh sách hóa đơn của khách hàng thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async preview(req, res, next) {
      try {
        const data = await service.previewInvoice(req.body);
        return sendSuccess(res, {
          message: 'Tính thử tiền nước thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async create(req, res, next) {
      try {
        const data = await service.createInvoice(req.body);
        return sendSuccess(res, {
          statusCode: 201,
          message: 'Lập hóa đơn thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },

    async update(req, res, next) {
      try {
        const data = await service.updateInvoice(req.params.id, req.body);
        return sendSuccess(res, {
          message: 'Cập nhật hóa đơn thành công',
          data,
        });
      } catch (err) {
        return next(err);
      }
    },
  };
}

module.exports = {
  createInvoiceController,
  invoiceController: createInvoiceController(),
};
