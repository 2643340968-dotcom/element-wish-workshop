using UnityEngine;

/// <summary>Stages the original workshop actors and samples the Blender flower's baked performance.</summary>
sealed class WaterWishPerformance
{
    readonly WorkshopStage stage;
    readonly Transform oxygen, hydrogen;
    readonly Vector3 oxygenScale, hydrogenScale, planting;
    readonly Vector3 oxygenCenter, hydrogenCenter;
    readonly Palm oxygenLeft, oxygenRight, hydrogenLeft, hydrogenRight;
    Palm secondHand;
    public const float HandsTogether = 2.36f, FormDrop = 3.55f, DropAlone = 4.46f;
    Transform otherHydrogen, flowerStand, stem, dew;
    GameObject flower;
    AnimationClip take;
    Renderer shadow;
    Vector3 fullFlowerScale, firstDew;
    Vector3 settledDropOffset;
    Quaternion settledStem, settledDrop;
    float breezeTime;
    float lastFrame = -1;

    public WaterWishPerformance(WorkshopStage stage, Vector3 oxygenScale, Vector3 hydrogenScale, Vector3 bench, float tableHeight)
    {
        this.stage = stage;
        oxygen = stage.oxygen;
        hydrogen = stage.visitors[0];
        this.oxygenScale = oxygenScale;
        this.hydrogenScale = hydrogenScale;
        planting = new Vector3(bench.x - .035f, tableHeight, bench.z + .105f);
        Measure(oxygen, "FloatingWisp", out oxygenCenter, out oxygenLeft, out oxygenRight);
        Measure(hydrogen, "Mitten", out hydrogenCenter, out hydrogenLeft, out hydrogenRight);
    }

    // Rotate the existing glove or wisp around its inner edge. Its outer tip is the
    // contact point even while the actor is turning or changing size.
    sealed class Palm
    {
        Transform node;
        Vector3 home, hinge, tip, reach, axis;
        Quaternion rest;
        int side;

        public Palm(Transform actor, Renderer hand, int side, float width, float travel)
        {
            this.side = side;
            node = hand.transform;
            var parent = node.parent;
            home = node.localPosition;
            rest = node.localRotation;
            Vector3 half = actor.right * (side * hand.bounds.extents.x);
            hinge = parent.InverseTransformPoint(hand.bounds.center - half * .80f);
            tip = node.InverseTransformPoint(hand.bounds.center + half * .86f);
            Vector3 reachDirection = actor.right * side + actor.up * .26f - actor.forward * 1.28f;
            reach = parent.InverseTransformVector(reachDirection * (width * travel));
            axis = parent.InverseTransformVector(actor.forward).normalized * Mathf.Sign(parent.localToWorldMatrix.determinant);
        }

        public Palm ForClone(Transform source, Transform clone)
        {
            var copy = (Palm)MemberwiseClone();
            string path = node.name;
            for (Transform p = node.parent; p != source; p = p.parent) path = p.name + "/" + path;
            copy.node = clone.Find(path);
            return copy;
        }

        public void Pose(float lift, float extension)
        {
            Quaternion turn = Quaternion.AngleAxis(side * lift, axis);
            node.localPosition = hinge + turn * (home - hinge) + reach * extension;
            node.localRotation = turn * rest;
        }

        public Vector3 Tip => node.TransformPoint(tip);
    }

    static void Measure(Transform actor, string palmName, out Vector3 center, out Palm left, out Palm right)
    {
        Renderer[] art = actor.Find("模型朝向").GetComponentsInChildren<Renderer>(true);
        Bounds body = art[0].bounds;
        Renderer leftHand = null, rightHand = null;
        foreach (Renderer part in art)
        {
            body.Encapsulate(part.bounds);
            if (!part.name.Contains(palmName)) continue;
            if (!leftHand || part.bounds.center.x < leftHand.bounds.center.x) leftHand = part;
            if (!rightHand || part.bounds.center.x > rightHand.bounds.center.x) rightHand = part;
        }
        center = actor.InverseTransformPoint(body.center);
        if (!leftHand || !rightHand || leftHand == rightHand)
            throw new System.InvalidOperationException("Missing paired " + palmName + " meshes");
        float travel = palmName == "Mitten" ? .074f : .044f;
        left = new Palm(actor, leftHand, -1, body.size.x, travel);
        right = new Palm(actor, rightHand, 1, body.size.x, travel);
    }

    public void Prepare()
    {
        if (flowerStand) return;
        otherHydrogen = Object.Instantiate(hydrogen, hydrogen.parent);
        otherHydrogen.name = "水分子里的第二位氢";
        secondHand = hydrogenLeft.ForClone(hydrogen, otherHydrogen);
        flowerStand = new GameObject("花瓣上的水滴 · 桌面演出").transform;
        flowerStand.SetParent(stage.transform, false);
        // The FBX's Blender studio camera looks toward Unity -Z; the desk camera looks along +Z.
        flowerStand.SetPositionAndRotation(planting, Quaternion.Euler(0, 180, 0));
        GameObject prefab = Resources.Load<GameObject>("Garden/FlowerDew");
        if (!prefab) throw new System.InvalidOperationException("Missing FlowerDew Blender asset");
        flower = Object.Instantiate(prefab, flowerStand, false);
        Animation animation = flower.GetComponentInChildren<Animation>(true);
        if (animation)
        {
            animation.playAutomatically = false;
            animation.Stop();
            take = animation.GetClip("FlowerDew");
            if (!take) take = animation.clip;
            if (!take) foreach (AnimationState state in animation) { take = state.clip; break; }
            animation.enabled = false;
        }
        foreach (Transform part in flower.GetComponentsInChildren<Transform>(true))
        {
            if (part.name == "DewRig") dew = part;
            if (part.name == "FlowerStemRig") stem = part;
        }
        if (!take || !dew || !stem) throw new System.InvalidOperationException("FlowerDew needs its take, stem and dew rigs");
        take.SampleAnimation(flower, 0f);
        fullFlowerScale = Vector3.one * (.465f / (dew.position.y - flowerStand.position.y));
        flowerStand.localScale = fullFlowerScale;
        firstDew = dew.position;

        // Reuse the baked set's soft contact shadow material and its actual tabletop limits.
        JournalMotion book = Object.FindObjectOfType<JournalMotion>();
        if (book && book.shadow)
        {
            shadow = Object.Instantiate(book.shadow, stage.transform);
            shadow.name = "花碟落影";
            shadow.transform.SetPositionAndRotation(new Vector3(planting.x + .025f, book.tableHeight + .001f, planting.z + .024f),
                Quaternion.Euler(90, 0, 0));
            var block = new MaterialPropertyBlock();
            block.SetVector("_TableEdges", book.tableEdges);
            block.SetFloat("_Weight", .62f);
            shadow.SetPropertyBlock(block);
        }
        Hide();
    }

    public void Sample(float seconds, float delta)
    {
        if (!flowerStand) Prepare();
        if (seconds == lastFrame)
        {
            if (seconds >= Chapter.EndingDuration)
            {
                breezeTime += delta;
                float angle = Mathf.Sin(breezeTime * 1.65f) * .85f * Mathf.SmoothStep(0f, 1f, breezeTime);
                Quaternion breeze = Quaternion.AngleAxis(angle, flowerStand.forward);
                stem.rotation = breeze * settledStem;
                dew.SetPositionAndRotation(stem.position + breeze * settledDropOffset, breeze * settledDrop);
            }
            return;
        }
        lastFrame = seconds;
        flowerStand.gameObject.SetActive(true);
        float bloom = Ease(2.31f, FormDrop + .10f, seconds);
        flowerStand.localScale = fullFlowerScale * Mathf.Max(.001f, bloom);
        if (shadow)
        {
            shadow.enabled = bloom > .02f;
            shadow.transform.localScale = new Vector3(.59f, .37f, 1f) * bloom;
        }
        float clipTime = Mathf.Clamp(seconds - FormDrop, 0f, take.length);
        take.SampleAnimation(flower, clipTime);
        if (seconds >= Chapter.EndingDuration)
        {
            settledStem = stem.rotation;
            settledDrop = dew.rotation;
            settledDropOffset = dew.position - stem.position;
            breezeTime = 0;
        }
        if (seconds >= DropAlone)
        {
            oxygen.gameObject.SetActive(false);
            hydrogen.gameObject.SetActive(false);
            otherHydrogen.gameObject.SetActive(false);
            return;
        }

        float meet = Ease(0, 1.19f, seconds);
        float invite = Ease(.98f, 1.95f, seconds);
        float clasp = Ease(1.43f, HandsTogether, seconds);
        float join = Ease(FormDrop, DropAlone, seconds);
        float midair = Mathf.Sin(Mathf.PI * meet);
        float size = Mathf.Lerp(.30f, 1f, Ease(0, .55f, seconds)) * (1f - join * .995f);
        float sway = Mathf.Sin(seconds * 3f) * (1f - join);
        Vector3 handhold = firstDew + new Vector3(-.015f + .011f * Mathf.Sin(seconds * 1.8f),
            -.030f + .010f * sway, -.14f);
        Camera camera = stage.deskCamera;
        float depth = camera.WorldToViewportPoint(handhold).z;
        Vector3 startO = camera.ViewportToWorldPoint(new Vector3(.445f, .615f, depth));
        Vector3 center = Vector3.Lerp(startO, handhold, meet) + Vector3.up * .045f * midair;
        center = Vector3.Lerp(center, dew.position, join);
        oxygen.gameObject.SetActive(true);
        oxygen.localScale = oxygenScale * .67f * size;
        float glance = 22f * Ease(.20f, .70f, seconds) - 40f * Ease(.78f, 1.40f, seconds)
            + 18f * Ease(1.68f, HandsTogether, seconds);
        oxygen.localRotation = Quaternion.Euler(9f + 3f * invite, glance, sway * 2.5f);
        SetAnchor(oxygen, oxygenCenter, center);
        oxygenLeft.Pose(Mathf.Lerp(-14f, 24f, invite), invite);
        float rightInvite = Ease(1.13f, 2.10f, seconds);
        oxygenRight.Pose(Mathf.Lerp(-14f, 24f, rightInvite), rightInvite);

        PlaceHydrogen(hydrogen, -1, hydrogenRight, oxygenLeft, seconds, meet, clasp, size, midair, sway, depth);
        PlaceHydrogen(otherHydrogen, 1, secondHand, oxygenRight, seconds, meet, clasp, size, midair, sway, depth);
    }

    void PlaceHydrogen(Transform actor, int side, Palm palm, Palm oxygenPalm, float time,
        float meet, float clasp, float size, float midair, float sway, float depth)
    {
        actor.gameObject.SetActive(true);
        actor.localScale = hydrogenScale * 1.44f * size;
        float look = Ease(.34f, 1.12f, time);
        float reach = Ease(side < 0 ? 1.16f : 1.31f, HandsTogether, time);
        actor.localRotation = Quaternion.Euler(9f, side * (3f + 43f * look - 9f * clasp) - 7f,
            side * (3f + 8f * midair) + sway * 2f);
        palm.Pose(Mathf.Lerp(-12f, 35f, reach), reach);
        Vector3 start = stage.deskCamera.ViewportToWorldPoint(new Vector3(side < 0 ? .37f : .514f, .52f, depth));
        SetAnchor(actor, hydrogenCenter, start);
        Vector3 begin = actor.position;
        actor.position += oxygenPalm.Tip - palm.Tip;
        actor.position = Vector3.Lerp(begin, actor.position, meet) +
            new Vector3(side * (.082f * midair + .104f * meet * (1f - clasp)), .057f * midair, 0);
    }

    static void SetAnchor(Transform actor, Vector3 localAnchor, Vector3 worldTarget)
        => actor.position += worldTarget - actor.TransformPoint(localAnchor);

    static float Ease(float a, float b, float value)
        => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, value));

    public void Hide()
    {
        if (!flowerStand) return;
        flowerStand.gameObject.SetActive(false);
        if (shadow) shadow.enabled = false;
        otherHydrogen.gameObject.SetActive(false);
        oxygenLeft.Pose(0, 0);
        oxygenRight.Pose(0, 0);
        hydrogenRight.Pose(0, 0);
        secondHand.Pose(0, 0);
        lastFrame = -1;
    }
}
