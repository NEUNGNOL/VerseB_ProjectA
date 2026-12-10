namespace ProjectA.Save
{
    /// <summary>
    /// 저장소 추상화. 직렬화된 문자열을 읽고 쓰기만 담당한다.
    /// 현재 구현: LocalSaveStore(PlayerPrefs). 추후 플랫폼 계정 기반 서버 저장소로 교체한다.
    /// (서버 저장은 비동기가 필요하므로 교체 시 SaveService에 비동기 경로를 추가한다.)
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>저장 데이터가 존재하는지.</summary>
        bool HasData();

        /// <summary>원본 문자열을 읽는다. 실패 시 false와 오류 메시지.</summary>
        bool TryRead(out string raw, out string error);

        /// <summary>원본 문자열을 쓴다. 실패 시 false와 오류 메시지.</summary>
        bool TryWrite(string raw, out string error);

        /// <summary>손상된 원본을 별도 키로 보관한다(사용자가 초기화를 선택했을 때만 호출).</summary>
        bool TryBackup(string raw, out string error);

        /// <summary>저장 데이터를 삭제한다.</summary>
        void Delete();
    }
}
