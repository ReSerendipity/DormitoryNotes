# P11-7 基色暖化实测

## 改动
- BuildingTeaching c3b7a3 -> c8b092
- BuildingCanteen  a8b8c8 -> b6b1a5
- BuildingDormitory b7a8a8 -> bfa99e

## 编译
- 错误 0，警告 31（均为 addons/dialogue_manager 既有警告）

## 审计
- SCENE_AUDIT_PASS checks=210 na=1 failures=0 groups=48/48 unimplemented=0

## 帧率（高档，三次）
- 第 1 次：average=47.2fps（>=45）
- 第 2 次：average=45.6fps（>=45）
- 第 3 次：average=47.6fps（>=45）

## 出图
- 白昼：reports/p10-p11warm-*.png（5 张）
- 夜间：reports/p11-p11warmN-*.png（5 张）
