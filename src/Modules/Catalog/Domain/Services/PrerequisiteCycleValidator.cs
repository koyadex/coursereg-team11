namespace CourseReg.Modules.Catalog.Domain.Services;

// Hợp đồng Domain Service kiểm tra đồ thị tiên quyết không tự trỏ và không có chu trình (hỗ trợ DIP/DI & unit test).
public interface IPrerequisiteCycleValidator
{
    void ValidateCanAdd(
        Guid courseIdentityId,
        Guid prerequisiteCourseId,
        IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingEdges);

    bool WouldCreateCycle(
        Guid courseIdentityId,
        Guid prerequisiteCourseId,
        IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingEdges);

    bool HasCycle(IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> edges);
}

// Domain Service thuần kiểm tra đồ thị tiên quyết có chứa tự trỏ hoặc chu trình (DFS 3 màu) hay không.
public sealed class PrerequisiteCycleValidator : IPrerequisiteCycleValidator
{
    private enum VisitState
    {
        Unvisited = 0,
        Visiting = 1,
        Visited = 2
    }

    // Chặn cạnh tiên quyết mới nếu tự trỏ hoặc tạo vòng lặp với tập cạnh hiện có.
    public void ValidateCanAdd(
        Guid courseIdentityId,
        Guid prerequisiteCourseId,
        IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingEdges)
    {
        ArgumentNullException.ThrowIfNull(existingEdges);

        if (courseIdentityId == Guid.Empty || prerequisiteCourseId == Guid.Empty)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.InvalidIdentifier,
                "Course identity ID and prerequisite course ID cannot be empty.");
        }

        if (courseIdentityId == prerequisiteCourseId)
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.SelfPrerequisite,
                "A course cannot require itself as a prerequisite.");
        }

        if (WouldCreateCycle(courseIdentityId, prerequisiteCourseId, existingEdges))
        {
            throw new CatalogDomainException(
                CatalogErrorCodes.PrerequisiteCycle,
                "Adding this prerequisite creates a circular dependency between courses.");
        }
    }

    // Trả về true nếu thêm cạnh courseIdentityId -> prerequisiteCourseId sẽ tạo chu trình.
    public bool WouldCreateCycle(
        Guid courseIdentityId,
        Guid prerequisiteCourseId,
        IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> existingEdges)
    {
        ArgumentNullException.ThrowIfNull(existingEdges);

        if (courseIdentityId == prerequisiteCourseId)
        {
            return true;
        }

        Dictionary<Guid, List<Guid>> adjacency = BuildAdjacency(existingEdges);

        if (!adjacency.TryGetValue(courseIdentityId, out List<Guid>? targets))
        {
            targets = [];
            adjacency[courseIdentityId] = targets;
        }

        if (!targets.Contains(prerequisiteCourseId))
        {
            targets.Add(prerequisiteCourseId);
        }

        return HasCycle(adjacency);
    }

    // Kiểm tra toàn bộ đồ thị tiên quyết có tồn tại chu trình hay không bằng DFS 3 màu (không đệ quy để tránh tràn stack).
    public bool HasCycle(IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> edges)
    {
        ArgumentNullException.ThrowIfNull(edges);
        return HasCycle(BuildAdjacency(edges));
    }

    private static Dictionary<Guid, List<Guid>> BuildAdjacency(
        IEnumerable<(Guid CourseIdentityId, Guid PrerequisiteCourseId)> edges)
    {
        Dictionary<Guid, List<Guid>> adjacency = [];
        foreach ((Guid courseId, Guid prerequisiteId) in edges)
        {
            if (!adjacency.TryGetValue(courseId, out List<Guid>? targets))
            {
                targets = [];
                adjacency[courseId] = targets;
            }

            targets.Add(prerequisiteId);
        }

        return adjacency;
    }

    private static bool HasCycle(Dictionary<Guid, List<Guid>> adjacency)
    {
        Dictionary<Guid, VisitState> states = [];
        Stack<(Guid Node, int NextChildIndex)> stack = new();

        foreach (Guid startNode in adjacency.Keys)
        {
            if (states.GetValueOrDefault(startNode) != VisitState.Unvisited)
            {
                continue;
            }

            states[startNode] = VisitState.Visiting;
            stack.Push((startNode, 0));

            while (stack.Count > 0)
            {
                (Guid current, int childIndex) = stack.Pop();

                if (!adjacency.TryGetValue(current, out List<Guid>? neighbors) || childIndex >= neighbors.Count)
                {
                    states[current] = VisitState.Visited;
                    continue;
                }

                stack.Push((current, childIndex + 1));

                Guid next = neighbors[childIndex];
                VisitState nextState = states.GetValueOrDefault(next);
                if (nextState == VisitState.Visiting)
                {
                    return true;
                }

                if (nextState == VisitState.Unvisited)
                {
                    states[next] = VisitState.Visiting;
                    stack.Push((next, 0));
                }
            }
        }

        return false;
    }
}
