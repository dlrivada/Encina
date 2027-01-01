```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    223.8 ns |     1.97 ns |   1.17 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    459.3 ns |     5.72 ns |   3.41 ns |  2.05 |    0.02 | 0.0234 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |    921.1 ns |    59.67 ns |  39.47 ns |  4.12 |    0.17 | 0.2260 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    468.8 ns |     3.13 ns |   1.86 ns |  2.09 |    0.01 | 0.0138 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  2,264.7 ns |    16.16 ns |   9.62 ns | 10.12 |    0.06 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |    925.1 ns |    26.96 ns |  17.83 ns |  4.13 |    0.08 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  3,005.3 ns |    84.82 ns |  56.10 ns | 13.43 |    0.25 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     |  9,374.3 ns |   171.02 ns | 113.12 ns | 41.89 |    0.52 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 17,255.2 ns |   906.48 ns | 539.43 ns | 77.10 |    2.32 | 1.2207 | 0.0305 |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    230.5 ns |    26.39 ns |   1.45 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    528.0 ns |   175.19 ns |   9.60 ns |  2.29 |    0.04 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,014.9 ns |   650.76 ns |  35.67 ns |  4.40 |    0.14 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    490.5 ns |   102.42 ns |   5.61 ns |  2.13 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  2,407.3 ns | 1,495.20 ns |  81.96 ns | 10.44 |    0.31 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |    924.7 ns |   403.75 ns |  22.13 ns |  4.01 |    0.09 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  2,932.2 ns |   301.34 ns |  16.52 ns | 12.72 |    0.09 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           |  9,430.8 ns | 2,342.79 ns | 128.42 ns | 40.92 |    0.53 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 16,780.4 ns | 8,097.19 ns | 443.83 ns | 72.80 |    1.71 | 1.2207 | 0.0305 |   20880 B |      186.43 |
