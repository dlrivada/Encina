```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     | 3           |    254.8 ns |   5.54 ns |   3.66 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     | 3           |    480.2 ns |  11.57 ns |   6.88 ns |  1.88 |    0.04 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 3           |  1,119.6 ns |  28.22 ns |  18.67 ns |  4.39 |    0.09 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     | 3           |    505.5 ns |   5.81 ns |   3.84 ns |  1.98 |    0.03 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 3           |  2,323.2 ns |  62.80 ns |  32.85 ns |  9.12 |    0.17 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 3           |    936.5 ns |  36.31 ns |  24.02 ns |  3.68 |    0.10 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 3           |  2,631.0 ns |  82.33 ns |  54.46 ns | 10.33 |    0.25 | 0.1411 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 3           |  7,759.4 ns | 250.58 ns | 165.74 ns | 30.45 |    0.75 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 3           | 14,319.2 ns | 487.34 ns | 322.35 ns | 56.20 |    1.43 | 1.2207 | 0.0153 |   20648 B |      184.36 |
|                          |            |                |             |             |             |           |           |       |         |        |        |           |             |
| Serialize_Small          | MediumRun  | 15             | 2           | 10          |    241.9 ns |   3.73 ns |   5.46 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | MediumRun  | 15             | 2           | 10          |    502.4 ns |  17.73 ns |  26.54 ns |  2.08 |    0.12 | 0.0234 |      - |     392 B |        3.50 |
| Serialize_Large          | MediumRun  | 15             | 2           | 10          |  1,025.5 ns |  45.92 ns |  65.85 ns |  4.24 |    0.28 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | MediumRun  | 15             | 2           | 10          |    519.2 ns |   5.24 ns |   7.52 ns |  2.15 |    0.06 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | MediumRun  | 15             | 2           | 10          |  2,662.5 ns |  66.71 ns |  97.79 ns | 11.01 |    0.47 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | MediumRun  | 15             | 2           | 10          |    995.4 ns |   5.78 ns |   8.29 ns |  4.12 |    0.10 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | MediumRun  | 15             | 2           | 10          |  2,894.5 ns |  24.62 ns |  35.31 ns | 11.97 |    0.30 | 0.1411 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | MediumRun  | 15             | 2           | 10          |  7,935.7 ns |  67.14 ns |  96.30 ns | 32.83 |    0.82 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | MediumRun  | 15             | 2           | 10          | 14,526.7 ns | 139.71 ns | 204.79 ns | 60.09 |    1.57 | 1.2207 |      - |   20648 B |      184.36 |
