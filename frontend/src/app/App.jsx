import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import Layout from './Layout';
import HomePage from './HomePage';
import PlaceholderPage from './PlaceholderPage';

const queryClient = new QueryClient();

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<Layout />}>
            <Route index element={<HomePage />} />
            <Route path="destinations" element={<PlaceholderPage title="Destinations" />} />
            <Route path="map" element={<PlaceholderPage title="Interactive Map" />} />
            <Route path="accommodations" element={<PlaceholderPage title="Accommodations" />} />
            <Route path="foods" element={<PlaceholderPage title="Traditional Foods" />} />
          </Route>
        </Routes>
      </BrowserRouter>
    </QueryClientProvider>
  );
}
