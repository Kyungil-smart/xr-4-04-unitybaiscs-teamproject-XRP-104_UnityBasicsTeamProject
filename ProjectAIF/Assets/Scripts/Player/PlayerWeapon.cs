using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.UIElements;
using static PlayerManager;

public class PlayerWeapon : MonoBehaviour, IAttackable
{
    [SerializeField] GameObject Player;
    [SerializeField] private Camera _camera;
    [SerializeField] private GameObject GrenadePoint;

    /// <summary>
    /// 플레이어가 현재 들고있는 무기를 저장하는 공간입니다.
    /// </summary>
    [Header("Weapon")]
    [SerializeField] public GameObject Pistol;
    [SerializeField] public GameObject Rifle;
    [SerializeField] public GameObject Grenade;

    private int _maxMagazine; 
    private int _currentMagazine = 30; 
    private int _damage;


    [Header("Attack")]
    [SerializeField] private float _attackRange;
    [SerializeField] private LayerMask _attackTargetLayer;
    [SerializeField] private int _attackDamage;

    /// <summary>
    /// 레이캐스트에 조준된 상대가 피격대상이 맞는지
    /// 맞다면 그 트랜스폼을 저장하는 공간입니다.
    /// </summary>
    private IDamageable _targetDamagable;
    private Transform _targetTransform;

    /// <summary>
    /// 플레이어가 무언가 동작을할때 거기에따른 움직임을 계산하기위한 변수를 저장하기위한 공간입니다.
    /// </summary>
    [Header("Slot")]
    [SerializeField] private Transform _pistolSlot;
    [SerializeField] private Transform _rifleslot;
    [SerializeField] private Transform _grenadeSlot;

    private Vector3 _basePosPistol;
    private Vector3 _downPosPistol;

    private Vector3 _basePosAR;
    private Vector3 _downPosAR;

    private Vector3 _basePosGre;
    private Vector3 _downPosGre;

    private Vector3 _velocityPistol;
    private Vector3 _velocityAR;
    private Vector3 _velocityGre;

    float _smoothTime = 0.15f;

    bool _pickPistol = false;
    bool _pickRifle = false;
    bool _pickGrenade = false;
    bool _reLoading = false;
    bool _isThrowing = false;
    bool _isTrhowCoroutin = false;
    bool _isSwapable = true;
    private Quaternion _targetRotation;
    private Vector3 _armPos;
    private Vector3 _idleArmPos;

    private PlayerManager _playerManager;

    /// <summary>
    /// 플레이어가 현재 들고있는 무기를 감지하는 변수이다
    /// 1.권총, 2.라이플, 3.수류탄
    /// </summary>
    public int PlayerCurrentWeapon = 0;

    

    private void Start()
    {
        CreateWeapon();
        WeaponPosCheck();
        _playerManager = PlayerManager.Instance;
    }
    private void Update()
    {
        OnButton();
        VisualSwap();
        if (_isThrowing && !_isTrhowCoroutin)
        {
            StartCoroutine(ThrowArmRotation());
        }
    }

    /// <summary>
    /// 처음 시작할때 주어져야하는 무기를 생성합니다.
    /// </summary>
    private void CreateWeapon()
    {
        GameObject pistol = Instantiate(Pistol);
        pistol.transform.SetParent(_pistolSlot, false);

        GameObject rifle = Instantiate(Rifle);
        rifle.transform.SetParent(_rifleslot, false);

        GameObject grenade = Instantiate(Grenade);
        grenade.transform.SetParent(_grenadeSlot, false);
    }

    /// <summary>
    /// 플레이가 입력하는 모든 버튼입력을 처리합니다
    /// </summary>
    private void OnButton()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            PlayerCurrentWeapon = 1;
            _pickPistol = true;
            _pickRifle = false;
            _pickGrenade = false;
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            PlayerCurrentWeapon = 2;
            _pickPistol = false;
            _pickRifle = true;
            _pickGrenade = false;
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            PlayerCurrentWeapon = 3;
            _pickPistol = false;
            _pickRifle = false;
            _pickGrenade = true;
        }
        if (Input.GetMouseButtonDown(0))
        {
            Attack(_damage);
        }

    }

    /// <summary>
    /// 시작과 동시에 무기슬롯이 어느위치에 놓여야하는지 계산하는 함수입니다
    /// TODO : 간이적으로 수치가 조정되어있으니 차후에 더욱 적절한 값 대입요망
    /// </summary>
    void WeaponPosCheck()
    {
        foreach (Transform Pistol in Player.GetComponentsInChildren<Transform>())
        {
            if (Pistol.name == "PistolSlot")
            {
                _pistolSlot = Pistol;
                break;
            }
        }
        _basePosPistol = _pistolSlot.localPosition;
        _downPosPistol = _basePosPistol + Vector3.down * 0.7f;


        foreach (Transform rifle in Player.GetComponentsInChildren<Transform>())
        {
            if (rifle.name == "RifleSlot")
            {
                _rifleslot = rifle;
                break;
            }
        }
        _basePosAR = _rifleslot.localPosition;
        _downPosAR = _basePosAR + Vector3.down * 0.7f;


        foreach (Transform Gre in Player.GetComponentsInChildren<Transform>())
        {
            if (Gre.name == "GrenadeSlot")
            {
                _grenadeSlot = Gre;
                break;
            }
        }
        _basePosGre = _grenadeSlot.localPosition;
        _downPosGre = _basePosGre + Vector3.down * 0.7f;

        _idleArmPos = _grenadeSlot.localPosition;
    }

    

    /// <summary>
    /// 무기가 스왑되는 시각적인 효과를 제공합니다.
    /// </summary>
    void VisualSwap()
    {
        if (_isSwapable == false)
        {
            return;
        }

        Vector3 TargetPistol = _pickPistol ? _basePosPistol : _downPosPistol;

        _pistolSlot.localPosition = Vector3.SmoothDamp
        (
        _pistolSlot.localPosition,
        TargetPistol,
        ref _velocityPistol,
        _smoothTime
        );

        Vector3 TargetAR = _pickRifle ? _basePosAR : _downPosAR;

        _rifleslot.localPosition = Vector3.SmoothDamp
        (
        _rifleslot.localPosition,
        TargetAR,
        ref _velocityAR,
        _smoothTime
        );

        Vector3 TargetGre = _pickGrenade ? _basePosGre : _downPosGre;

        _grenadeSlot.localPosition = Vector3.SmoothDamp
        (
        _grenadeSlot.localPosition,
        TargetGre,
        ref _velocityGre,
        _smoothTime
        );
    }

    /// <summary>
    /// 마우스 좌클릭시 실제로 공격을 수행하는 로직을 실행합니다
    /// </summary>

    public void Attack(int damage)
    {
        if (_currentMagazine <= 0)
        {
            Reload();
        }

        if (PlayerCurrentWeapon == 1 || PlayerCurrentWeapon == 2)
        {
            DetectTarget();
            if (_reLoading != true)
            {
                Fire();
            }
        }

        if (PlayerCurrentWeapon == 3)
        {
            if (_isThrowing == false) Throw();
        }
    }

    /// <summary>
    /// 레이캐스트에 잡힌 에너미 레이어의 객체를 저장합니다
    /// </summary>
    private void DetectTarget()
    {
        Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, _attackRange, _attackTargetLayer))
        {
            if (_targetTransform != hit.transform)
            {
                _targetTransform = hit.transform;
                _targetDamagable = hit.transform.GetComponent<IDamageable>();
            }
        }
        else
        {
            _targetDamagable = null;
            _targetTransform = null;
        }
    }

    // 권총과 Rifle의 경우 데미지를줌
    private void Fire()
    {
        _isSwapable = false;
        if (_targetDamagable == null)
        {
            return;
        }
        if (PlayerCurrentWeapon == 3)
        {
            return;
        }

        // TODO : 몬스터에게 데미지를 주는 기능

        _isSwapable = true;
    }

    // 장전할것은 명령하는 함수
    private void Reload()
    {
        if (_reLoading) return;

        _reLoading = true;
        _isSwapable = false;
        StartCoroutine(ReLoadRoutine());
    }

    // 장전하는 모션 총구를 살짝 플레이쪽으로 돌리며 현재 총알수가 장전됩니다
    private IEnumerator ReLoadRoutine()
    {

        if (PlayerCurrentWeapon == 1)
        {
            _targetRotation = _pistolSlot.localRotation * Quaternion.Euler(0, -45, 0);
            
            // TODO : 사운드 입력  철컥! 장전소리!


            while (Quaternion.Angle(_pistolSlot.localRotation, _targetRotation) > 0.1f)
            {
                _pistolSlot.localRotation = Quaternion.RotateTowards
                (
                _pistolSlot.localRotation,
                _targetRotation,
                100f * Time.deltaTime
                );

                yield return null;
            }

            yield return new WaitForSeconds(1f);
            _currentMagazine = _maxMagazine;

            _targetRotation = _pistolSlot.localRotation * Quaternion.Euler(0, 45, 0);
            while (Quaternion.Angle(_pistolSlot.localRotation, _targetRotation) > 0.1f)
            {
                _pistolSlot.localRotation = Quaternion.RotateTowards
                (
                _pistolSlot.localRotation,
                _targetRotation,
                100f * Time.deltaTime
                );

                yield return null;
            }

            _reLoading = false;
            _isSwapable = true;
        }

        if (PlayerCurrentWeapon == 2)
        {
            _targetRotation = _rifleslot.localRotation * Quaternion.Euler(0, -45, 0);

            // TODO : 사운드 입력  철컥! 장전소리!


            while (Quaternion.Angle(_rifleslot.localRotation, _targetRotation) > 0.1f)
            {
                _rifleslot.localRotation = Quaternion.RotateTowards
                (
                _rifleslot.localRotation,
                _targetRotation,
                100f * Time.deltaTime
                );

                yield return null;
            }

            yield return new WaitForSeconds(1f);
            _currentMagazine = _maxMagazine;

            _targetRotation = _rifleslot.localRotation * Quaternion.Euler(0, 45, 0);
            while (Quaternion.Angle(_rifleslot.localRotation, _targetRotation) > 0.1f)
            {
                _rifleslot.localRotation = Quaternion.RotateTowards
                (
                _rifleslot.localRotation,
                _targetRotation,
                100f * Time.deltaTime
                );

                yield return null;
            }

            _reLoading = false;
            _isSwapable = true;
        }


    }

    // 수류탄을 던지는 모션과 수류탄생성및 포물선 각도로 발사하는 기능을 담은 함수
    void Throw()
    {
        _isThrowing = true;
        _isSwapable = false;
        // 수류탄 투척시 팔회전 각도 계산
        _armPos = _grenadeSlot.localPosition + new Vector3(0.6f, 1.6f, -0.45f);
    }

    IEnumerator ThrowArmRotation()
    {
        _isTrhowCoroutin = true;
        /// <summary>
        /// 실제 수류탄이 아닌 플레이어가 손에 들고있던 이미지가 화면바깥으로 벗어난다
        /// </summary>
        while (Vector3.Distance(_grenadeSlot.localPosition, _armPos) > 0.01f)
        {
            _grenadeSlot.localPosition = Vector3.SmoothDamp
            (
                _grenadeSlot.localPosition,
                _armPos,
                ref _velocityGre,
                _smoothTime
            );

            yield return null;
        }
        // 여기서 수류탄 생성 및 투척
        GrenadeInstantiate();
        // 5초 대기
        yield return new WaitForSeconds(0.5f);
        _velocityGre = Vector3.down * 0.5f;

        /// <summary>
        /// 화면밖으로 벗어났던 수류탄 이미지가 다시 화면안으로 돌아온다.
        /// </summary>
        while (Vector3.Distance(_grenadeSlot.localPosition, _idleArmPos) > 0.01f)
        {
            _grenadeSlot.localPosition = Vector3.SmoothDamp
            (
                _grenadeSlot.localPosition,
                _idleArmPos,
                ref _velocityGre,
                _smoothTime
            );

            yield return null;
        }

        _isThrowing = false;
        _isTrhowCoroutin = false;
        _isSwapable = true;
    }

    /// <summary>
    /// 수류탄이 생성된 이후 포물선을 그리며 날아가는 코드
    /// </summary>
    void GrenadeInstantiate()
    {
        GameObject grenadeObj = Instantiate(Grenade, GrenadePoint.transform.position, GrenadePoint.transform.rotation);

        Rigidbody rb = grenadeObj.GetComponent<Rigidbody>();
        rb.isKinematic = false;

        SphereCollider col = grenadeObj.AddComponent<SphereCollider>();
        col.radius = 0.15f;      
        col.isTrigger = false;

        Vector3 throwDir = GrenadePoint.transform.forward * 12f + GrenadePoint.transform.up * 6f;

        rb.AddForce(throwDir, ForceMode.Impulse);
    }

    
}
