```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.41GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |   408.6 ns |   5.48 ns |  3.62 ns |  1.00 |    0.00 | 0.0043 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |   950.6 ns |   5.07 ns |  3.35 ns |  2.33 |    0.02 | 0.0153 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 2,105.9 ns |  19.71 ns | 13.04 ns |  5.15 |    0.05 | 0.1488 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |   889.6 ns |   5.04 ns |  3.00 ns |  2.18 |    0.02 | 0.0086 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 4,991.5 ns |  81.28 ns | 53.76 ns | 12.22 |    0.16 | 0.3052 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 1,697.5 ns |   8.41 ns |  5.56 ns |  4.15 |    0.04 | 0.0324 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 5,355.5 ns |  37.90 ns | 25.07 ns | 13.11 |    0.13 | 0.0839 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
|                          |            |                |             |            |           |          |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |   390.0 ns |  16.62 ns |  0.91 ns |  1.00 |    0.00 | 0.0043 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |   919.6 ns | 106.89 ns |  5.86 ns |  2.36 |    0.01 | 0.0153 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           | 2,054.4 ns | 340.27 ns | 18.65 ns |  5.27 |    0.04 | 0.1488 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |   886.9 ns |  63.49 ns |  3.48 ns |  2.27 |    0.01 | 0.0086 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           | 4,890.0 ns | 527.78 ns | 28.93 ns | 12.54 |    0.07 | 0.3052 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           | 1,692.7 ns | 196.95 ns | 10.80 ns |  4.34 |    0.03 | 0.0324 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           | 5,245.0 ns | 862.45 ns | 47.27 ns | 13.45 |    0.11 | 0.0839 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | ShortRun   | 3              | 1           |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | ShortRun   | 3              | 1           |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |

Benchmarks with issues:
  SerializationBenchmarks.MaskObject_Medium: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Large: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Medium: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Large: ShortRun(IterationCount=3, LaunchCount=1, WarmupCount=3)
