import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Route, Routes } from 'react-router-dom';
import Layout from './Layout';
import HomePage from './HomePage';
import PlaceholderPage from './PlaceholderPage';
import { AuthProvider } from '../features/auth/AuthContext';
import ProtectedRoute from '../features/auth/ProtectedRoute';
import LoginPage from '../features/auth/LoginPage';
import RegisterPage from '../features/auth/RegisterPage';
import ProfilePage from '../features/auth/ProfilePage';
import ManageContentPage from '../features/admin/ManageContentPage';
import CreateDestinationPage from '../features/admin/CreateDestinationPage';
import EditDestinationPage from '../features/admin/EditDestinationPage';
import AdminPage from '../features/admin/AdminPage';
import DestinationsPage from '../features/destinations/DestinationsPage';
import DestinationDetailPage from '../features/destinations/DestinationDetailPage';
import AccommodationsPage from '../features/accommodations/AccommodationsPage';
import AccommodationDetailPage from '../features/accommodations/AccommodationDetailPage';
import FoodsPage from '../features/foods/FoodsPage';
import FoodDetailPage from '../features/foods/FoodDetailPage';
import RestaurantsPage from '../features/restaurants/RestaurantsPage';
import RestaurantDetailPage from '../features/restaurants/RestaurantDetailPage';
import FavoritesPage from '../features/favorites/FavoritesPage';
import TripsListPage from '../features/trips/TripsListPage';
import TripPlannerPage from '../features/trips/TripPlannerPage';
import SharedTripPage from '../features/trips/SharedTripPage';
import MapPage from '../features/map/MapPage';

const queryClient = new QueryClient();

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AuthProvider>
        <BrowserRouter>
          <Routes>
            <Route path="/" element={<Layout />}>
              <Route index element={<HomePage />} />
              <Route path="destinations" element={<DestinationsPage />} />
              <Route path="destinations/:slug" element={<DestinationDetailPage />} />
              <Route path="map" element={<MapPage />} />
              <Route path="accommodations" element={<AccommodationsPage />} />
              <Route path="accommodations/:slug" element={<AccommodationDetailPage />} />
              <Route path="restaurants" element={<RestaurantsPage />} />
              <Route path="restaurants/:slug" element={<RestaurantDetailPage />} />
              <Route path="foods" element={<FoodsPage />} />
              <Route path="foods/:slug" element={<FoodDetailPage />} />
              <Route path="login" element={<LoginPage />} />
              <Route path="register" element={<RegisterPage />} />
              <Route
                path="favorites"
                element={
                  <ProtectedRoute>
                    <FavoritesPage />
                  </ProtectedRoute>
                }
              />
              <Route path="trips/shared/:token" element={<SharedTripPage />} />
              <Route
                path="trips"
                element={
                  <ProtectedRoute>
                    <TripsListPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="trips/:id"
                element={
                  <ProtectedRoute>
                    <TripPlannerPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="profile"
                element={
                  <ProtectedRoute>
                    <ProfilePage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="manage"
                element={
                  <ProtectedRoute allowedRoles={['ContentManager', 'Admin']}>
                    <ManageContentPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="manage/destinations/new"
                element={
                  <ProtectedRoute allowedRoles={['ContentManager', 'Admin']}>
                    <CreateDestinationPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="manage/destinations/:id/edit"
                element={
                  <ProtectedRoute allowedRoles={['ContentManager', 'Admin']}>
                    <EditDestinationPage />
                  </ProtectedRoute>
                }
              />
              <Route
                path="admin"
                element={
                  <ProtectedRoute allowedRoles={['Admin']}>
                    <AdminPage />
                  </ProtectedRoute>
                }
              />
            </Route>
          </Routes>
        </BrowserRouter>
      </AuthProvider>
    </QueryClientProvider>
  );
}
