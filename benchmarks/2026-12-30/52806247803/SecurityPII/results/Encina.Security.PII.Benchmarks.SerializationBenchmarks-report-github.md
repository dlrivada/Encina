```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    338.0 ns |   1.03 ns |  0.68 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    655.0 ns |   6.24 ns |  4.12 ns |  1.94 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,347.3 ns |  20.84 ns | 13.79 ns |  3.99 |    0.04 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    639.6 ns |   1.24 ns |  0.74 ns |  1.89 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,268.8 ns |   7.75 ns |  4.61 ns |  9.67 |    0.02 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,022.1 ns |   4.96 ns |  3.28 ns |  3.02 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,073.7 ns |  22.67 ns | 15.00 ns | 12.05 |    0.05 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,216.3 ns |  47.48 ns | 28.25 ns | 39.10 |    0.11 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,727.1 ns |  86.24 ns | 57.05 ns | 73.15 |    0.21 | 0.2441 |   20880 B |      186.43 |
|                          |            |                |             |             |           |          |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    339.3 ns |   7.28 ns |  0.40 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    666.1 ns |   4.77 ns |  0.26 ns |  1.96 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,423.0 ns | 530.19 ns | 29.06 ns |  4.19 |    0.07 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    639.4 ns |   5.77 ns |  0.32 ns |  1.88 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,564.4 ns |  34.98 ns |  1.92 ns | 10.51 |    0.01 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,046.3 ns |  58.71 ns |  3.22 ns |  3.08 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,066.7 ns | 109.44 ns |  6.00 ns | 11.99 |    0.02 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,222.8 ns | 119.22 ns |  6.54 ns | 38.97 |    0.04 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,893.1 ns | 743.86 ns | 40.77 ns | 73.37 |    0.13 | 0.2441 |   20880 B |      186.43 |
