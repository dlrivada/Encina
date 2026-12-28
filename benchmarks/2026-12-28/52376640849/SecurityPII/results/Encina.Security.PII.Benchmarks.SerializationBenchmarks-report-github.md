```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    424.4 ns |     3.20 ns |   2.12 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    913.8 ns |     6.88 ns |   3.60 ns |  2.15 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,949.7 ns |    24.49 ns |  16.20 ns |  4.59 |    0.04 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    887.0 ns |     6.05 ns |   3.60 ns |  2.09 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,540.4 ns |    71.72 ns |  47.44 ns | 10.70 |    0.12 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,701.3 ns |     6.98 ns |   4.15 ns |  4.01 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  5,021.4 ns |    27.68 ns |  18.31 ns | 11.83 |    0.07 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 15,052.0 ns |    90.34 ns |  59.75 ns | 35.47 |    0.22 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 27,680.7 ns |   171.28 ns | 101.93 ns | 65.23 |    0.38 | 1.2207 |      - |   20648 B |      184.36 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    417.2 ns |    41.87 ns |   2.29 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    901.9 ns |    76.38 ns |   4.19 ns |  2.16 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,873.0 ns |   362.67 ns |  19.88 ns |  4.49 |    0.05 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    901.3 ns |    16.54 ns |   0.91 ns |  2.16 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,628.5 ns |   177.65 ns |   9.74 ns | 11.09 |    0.06 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,775.1 ns |   283.36 ns |  15.53 ns |  4.25 |    0.04 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,995.8 ns |   172.73 ns |   9.47 ns | 11.97 |    0.06 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 15,031.4 ns |   727.30 ns |  39.87 ns | 36.03 |    0.19 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 26,633.7 ns | 2,688.18 ns | 147.35 ns | 63.84 |    0.43 | 1.2207 |      - |   20648 B |      184.36 |
