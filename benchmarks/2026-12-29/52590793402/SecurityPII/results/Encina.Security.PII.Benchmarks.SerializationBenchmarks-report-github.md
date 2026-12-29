```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    338.6 ns |   1.35 ns |   0.89 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    653.8 ns |   8.38 ns |   5.54 ns |  1.93 |    0.02 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,332.3 ns |  21.48 ns |  14.20 ns |  3.94 |    0.04 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    639.4 ns |   1.85 ns |   1.22 ns |  1.89 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,308.5 ns | 158.34 ns | 104.73 ns |  9.77 |    0.30 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,013.5 ns |   4.97 ns |   3.29 ns |  2.99 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,038.3 ns |  30.78 ns |  20.36 ns | 11.93 |    0.06 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,177.6 ns |  84.13 ns |  55.65 ns | 38.92 |    0.18 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,874.4 ns |  73.74 ns |  43.88 ns | 73.47 |    0.22 | 0.2441 |   20880 B |      186.43 |
|                          |            |                |             |             |           |           |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    341.9 ns |   8.87 ns |   0.49 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    668.7 ns |   6.17 ns |   0.34 ns |  1.96 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,444.7 ns |  74.84 ns |   4.10 ns |  4.23 |    0.01 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    641.8 ns |  13.54 ns |   0.74 ns |  1.88 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,517.8 ns | 411.47 ns |  22.55 ns | 10.29 |    0.06 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,033.7 ns |  21.08 ns |   1.16 ns |  3.02 |    0.00 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,089.0 ns | 272.45 ns |  14.93 ns | 11.96 |    0.04 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,236.1 ns | 360.82 ns |  19.78 ns | 38.71 |    0.07 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,759.0 ns | 512.30 ns |  28.08 ns | 72.42 |    0.11 | 0.2441 |   20880 B |      186.43 |
