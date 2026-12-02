require('dotenv').config();
const { createApp } = require('./app');

const PORT = Number(process.env.PORT || 5000);
const app = createApp();

app.listen(PORT, () => {
  console.log(`AquaBill Backend Server running at http://localhost:${PORT}`);
});
