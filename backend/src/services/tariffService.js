const defaultTariffModel = require('../models/tariffModel');
const { validateTariffPayload } = require('../validators/tariffValidator');
const { AppError } = require('../utils/apiResponse');

/**
 * Factory creating the Water Tariff service with injectable repository for testability.
 */
function createTariffService(tariffRepo = defaultTariffModel) {
  return {
    async listTariffs(query = {}) {
      const page = Math.max(1, Number(query.page || 1));
      const limit = Math.min(100, Math.max(1, Number(query.limit || 10)));
      const { items, total } = await tariffRepo.findAll({
        customer_type_id: query.customer_type_id,
        status: query.status,
        page,
        limit,
      });
      return { items, meta: { page, limit, total } };
    },

    async getTariffById(id) {
      const tariff = await tariffRepo.findById(id);
      if (!tariff) {
        throw new AppError('Không tìm thấy biểu giá nước', 404, 'TARIFF_NOT_FOUND');
      }
      return tariff;
    },

    async createTariff(payload) {
      validateTariffPayload(payload, { isUpdate: false });
      const sortedTiers = [...payload.tiers].sort((a, b) => Number(a.tier_order) - Number(b.tier_order));
      return tariffRepo.create({ ...payload, tiers: sortedTiers });
    },

    async updateTariff(id, payload) {
      const existing = await tariffRepo.findById(id);
      if (!existing) {
        throw new AppError('Không tìm thấy biểu giá nước', 404, 'TARIFF_NOT_FOUND');
      }
      validateTariffPayload(payload, { isUpdate: true });
      const nextPayload = { ...payload };
      if (Array.isArray(payload.tiers)) {
        nextPayload.tiers = [...payload.tiers].sort((a, b) => Number(a.tier_order) - Number(b.tier_order));
      }
      return tariffRepo.update(id, nextPayload);
    },

    async deactivateTariff(id) {
      const existing = await tariffRepo.findById(id);
      if (!existing) {
        throw new AppError('Không tìm thấy biểu giá nước', 404, 'TARIFF_NOT_FOUND');
      }
      return tariffRepo.deactivate(id);
    },
  };
}

module.exports = {
  createTariffService,
  tariffService: createTariffService(),
};
