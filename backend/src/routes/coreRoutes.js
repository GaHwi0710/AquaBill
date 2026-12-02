const express = require('express');
const authRoutes = require('./authRoutes');
const customerMeterRoutes = require('./customerMeterRoutes');
const paymentReportSettingsRoutes = require('./paymentReportSettingsRoutes');

const router = express.Router();

router.use('/auth', authRoutes);
router.use('/', customerMeterRoutes);
router.use('/', paymentReportSettingsRoutes);

module.exports = router;
