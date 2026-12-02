require('dotenv').config();
const { createApp } = require('./app');
const { initDatabase } = require('./config/db');

const PORT = Number(process.env.PORT || 5000);

async function start() {
  await initDatabase();
  const app = createApp();
  app.listen(PORT, () => {
    console.log(`AquaBill Unified Server running at http://localhost:${PORT}`);
  });
}

start();
