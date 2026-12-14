using System;
using System.Collections.Generic;

namespace ProjectA.Farm
{
    /// <summary>
    /// 씨앗 상점의 구매 예정 목록 (장바구니). 씨앗 고유 ID와 수량만 가진다.
    /// 선택 상태를 카드 UI에 저장하지 않고 여기서 관리하므로, 페이지를 넘겨도 선택이 유지된다.
    /// 담을 수 있는 종류 수에는 제한이 없다.
    /// </summary>
    public class PurchaseCart
    {
        [Serializable]
        public struct Line
        {
            public string seedId;
            public int quantity;
            public Line(string seedId, int quantity) { this.seedId = seedId; this.quantity = quantity; }
        }

        private readonly List<Line> lines = new List<Line>();

        /// <summary>목록이 바뀔 때마다 (추가·삭제·수량 변경·비우기).</summary>
        public event Action Changed;

        public IReadOnlyList<Line> Lines => lines;
        public int Count => lines.Count;
        public bool IsEmpty => lines.Count == 0;

        public bool Contains(string seedId) => IndexOf(seedId) >= 0;

        public int GetQuantity(string seedId)
        {
            int i = IndexOf(seedId);
            return i >= 0 ? lines[i].quantity : 0;
        }

        /// <summary>처음 담을 때 수량은 1. 이미 있으면 아무것도 안 한다.</summary>
        public bool Add(string seedId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(seedId) || Contains(seedId)) return false;
            lines.Add(new Line(seedId, Math.Max(1, quantity)));
            Changed?.Invoke();
            return true;
        }

        public bool Remove(string seedId)
        {
            int i = IndexOf(seedId);
            if (i < 0) return false;
            lines.RemoveAt(i);
            Changed?.Invoke();
            return true;
        }

        /// <summary>담겨 있으면 빼고, 없으면 담는다. 담았으면 true.</summary>
        public bool Toggle(string seedId)
        {
            if (Remove(seedId)) return false;
            return Add(seedId);
        }

        /// <summary>수량 변경 (1 미만이면 1).</summary>
        public void SetQuantity(string seedId, int quantity)
        {
            int i = IndexOf(seedId);
            if (i < 0) return;
            quantity = Math.Max(1, quantity);
            if (lines[i].quantity == quantity) return;
            lines[i] = new Line(seedId, quantity);
            Changed?.Invoke();
        }

        public void Clear()
        {
            if (lines.Count == 0) return;
            lines.Clear();
            Changed?.Invoke();
        }

        /// <summary>조건에 안 맞는 씨앗을 뺀다 (예: 판매 목록에서 사라진 씨앗). 뺀 개수를 돌려준다.</summary>
        public int RemoveWhere(Predicate<string> remove)
        {
            int n = lines.RemoveAll(l => remove(l.seedId));
            if (n > 0) Changed?.Invoke();
            return n;
        }

        private int IndexOf(string seedId)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].seedId == seedId) return i;
            return -1;
        }
    }
}
