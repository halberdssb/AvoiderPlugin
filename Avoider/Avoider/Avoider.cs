using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Color = UnityEngine.Color;

namespace Avoider
{

    public class Avoider : MonoBehaviour
    {
        private NavMeshAgent agent;
        private PoissonDiscSampler poissonDiscSampler;

        [SerializeField]
        [Tooltip("Object the avoider will avoid.")]
        private GameObject avoidee;
        [SerializeField]
        [Tooltip("The avoider will avoid the avoidee if it is closer than this distance from it.")]
        private float avoidRange;
        [SerializeField]
        [Tooltip("Speed the avoider will run away from the avoidee.")]
        private float runAwaySpeed;
        [SerializeField]
        [Tooltip("Show debug rays of avoider sight.")]
        private bool visualizeSightRays;

        [SerializeField] private LayerMask avoideeLayerMask;
        [SerializeField] private LayerMask avoiderLayerMask;

        private float raycastDistance = 100f;

        private float minDistanceBetweenPoints = 0.5f;
        private float pointDrawDistance = 4f;

        private int tickRate = 2; // ticks per second
        private float tickTimer;

        private Vector3 pointToMoveTo;
        private bool moving;

        private IEnumerable<Vector2> points;
        private Vector3[] centeredPoints;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = runAwaySpeed;

            GetNewDiscSampler();

            tickTimer = 1f / tickRate;
        }

        void OnValidate()
        {
            if (!TryGetComponent<NavMeshAgent>(out agent))
            {
                Debug.LogWarning("Avoider requires NavMeshAgent on GameObject. Please add a NavMeshAgent to " + name + " and bake a NavMeshSurface.", this);
            }
        }

        private void GetNewDiscSampler()
        {
            poissonDiscSampler = new PoissonDiscSampler(pointDrawDistance, pointDrawDistance, minDistanceBetweenPoints);
            points = poissonDiscSampler.Samples();
            centeredPoints = ConvertPointsFromPoissonDisc();
        }

        // Update is called once per frame
        void Update()
        {
            // only check on tick timer
            if (CheckTick())
            {
                GetNewDiscSampler();
                ConvertPointsToLocalSpace();

                if (IsAvoideeInRange())
                {
                    // move if visible to avoidee
                    if (IsVisibleByAvoidee())
                    {
                        //Debug.Log("is visible");
                        // check if valid point is available
                        if (TryGetClosestNonVisiblePoint(centeredPoints, out Vector3 closestViablePoint))
                        {
                            pointToMoveTo = closestViablePoint;
                            agent.SetDestination(pointToMoveTo);
                            //Debug.Log("move!");
                        }
                    }
                }

            }

            UpdateTickTimer();
        }

        private bool IsVisibleByAvoidee()
        {
            return IsPointVisibleByPlayer(transform.position, gameObject);
        }

        private Vector3[] ConvertPointsFromPoissonDisc()
        {
            List<Vector3> convertedPoints = new List<Vector3>();
            foreach (Vector2 point in points)
            {
                convertedPoints.Add(CenterPointAroundZero(point));
            }
            return convertedPoints.ToArray();
        }

        private Vector3 CenterPointAroundZero(Vector3 point)
        {
            Vector3 centeredPoint = new Vector3(point.x, 0, point.y);

            // center point around 0
            centeredPoint.x -= pointDrawDistance / 2f;
            centeredPoint.z -= pointDrawDistance / 2f;

            return centeredPoint;
        }

        private Vector3[] ConvertPointsToLocalSpace()
        {
            List<Vector3> localPoints = new List<Vector3>();
            for (int i = 0; i < centeredPoints.Count(); i++)
            {
                localPoints.Add(centeredPoints[i] + transform.position);
            }

            centeredPoints = localPoints.ToArray();
            return localPoints.ToArray();
        }

        private bool IsPointVisibleByPlayer(Vector3 point, GameObject excludedGameObject = null)
        {
            Vector3 distanceToAvoidee = point - avoidee.transform.position;

            if (Physics.Raycast(avoidee.transform.position, distanceToAvoidee.normalized, out RaycastHit hitInfo, raycastDistance, avoideeLayerMask))
            {
                Debug.Log(hitInfo.collider.gameObject);
                if (excludedGameObject != null && hitInfo.collider.gameObject == excludedGameObject)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryGetClosestNonVisiblePoint(Vector3[] candidatePoints, out Vector3 closestViablePoint)
        {
            // start furthest point at max distance from player
            closestViablePoint = transform.position + (Vector3.one * avoidRange * 2);

            bool viablePointFound = false;

            foreach (Vector3 point in candidatePoints)
            {
                if (!IsPointVisibleByPlayer(point, gameObject) && !Physics.Raycast(transform.position, (point - transform.position), raycastDistance, avoiderLayerMask))
                {
                    if (GetDistanceFromAvoider(point) < GetDistanceFromAvoider(closestViablePoint))
                    {
                        closestViablePoint = point;
                        viablePointFound = true;
                    }
                }
            }

            return viablePointFound;
        }

        private float GetDistanceFromAvoider(Vector3 point)
        {
            return (point - transform.position).magnitude;
        }

        private void UpdateTickTimer()
        {
            tickTimer -= Time.deltaTime;
        }

        private bool CheckTick()
        {
            if (tickTimer <= 0)
            {
                tickTimer = 1f / tickRate;
                return true;
            }

            return false;
        }

        private void MoveTowardsViablePoint()
        {
            Vector3.Lerp(transform.position, pointToMoveTo, Time.deltaTime * runAwaySpeed);

            float stopMoveTolerance = 0.1f;
            if ((transform.position - pointToMoveTo).sqrMagnitude < 0.1f)
            {
                moving = false;
            }
        }

        private void OnDrawGizmos()
        {
            if (Application.isPlaying)
            {
                foreach (Vector3 point in centeredPoints)
                {
                    if (IsPointVisibleByPlayer(point))
                    {
                        Gizmos.color = Color.red;
                    }
                    else
                    {
                        Gizmos.color = Color.green;
                    }

                    Gizmos.DrawLine(transform.position, point);
                }
            }
        }

        private bool IsAvoideeInRange()
        {
            return ((transform.position - avoidee.transform.position).sqrMagnitude < avoidRange * avoidRange);
        }
    }

}
