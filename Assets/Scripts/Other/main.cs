using UnityEngine;

public class main : MonoBehaviour
{
    // Handler for SkeletalTracking thread.
    public GameObject m_tracker;
    private SkeletalTrackingProvider m_skeletalTrackingProvider;
    public BackgroundData m_lastFrameData = new BackgroundData();

    void OnEnable()
    {
        //tracker ids needed for when there are two trackers
        const int TRACKER_ID = 0;
        m_skeletalTrackingProvider = new SkeletalTrackingProvider(TRACKER_ID);
    }

    void Update()
    {
        if (m_skeletalTrackingProvider.IsRunning)
        {
            if (m_skeletalTrackingProvider.GetCurrentFrameData(ref m_lastFrameData))
            {
                // 人数がゼロのフレームも渡し、最後の手の位置が残らないようにする。
                m_tracker.GetComponent<TrackerHandler>().updateTracker(m_lastFrameData);
            }
        }
    }

    void OnDisable()
    {
        m_skeletalTrackingProvider.Dispose();
        m_skeletalTrackingProvider = null;
    }
}
