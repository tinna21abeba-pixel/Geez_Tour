import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { favoritesApi } from './favoritesApi';

export function useFavorites() {
  const { isAuthenticated } = useAuth();
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  const { data: favorites = [], isLoading, isError, error } = useQuery({
    queryKey: ['favorites'],
    queryFn: () => favoritesApi.getFavorites(),
    enabled: isAuthenticated
  });

  const toggleMutation = useMutation({
    mutationFn: ({ targetType, targetId, currentlySaved }) =>
      currentlySaved
        ? favoritesApi.removeFavorite(targetType, targetId)
        : favoritesApi.addFavorite(targetType, targetId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['favorites'] });
    }
  });

  function isFavorited(targetType, targetId) {
    if (!isAuthenticated || !targetId) {
      return false;
    }
    const normalizedType = String(targetType).toLowerCase();
    return favorites.some(
      (item) =>
        String(item.targetType).toLowerCase() === normalizedType &&
        item.targetId === targetId
    );
  }

  function toggleFavorite(targetType, targetId) {
    if (!isAuthenticated) {
      navigate('/login');
      return;
    }
    const currentlySaved = isFavorited(targetType, targetId);
    toggleMutation.mutate({ targetType, targetId, currentlySaved });
  }

  return {
    favorites,
    isLoading,
    isError,
    error,
    isFavorited,
    toggleFavorite,
    isPending: toggleMutation.isPending
  };
}
