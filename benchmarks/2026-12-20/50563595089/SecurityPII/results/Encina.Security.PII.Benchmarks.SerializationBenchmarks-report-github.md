```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     | 3           |   340.4 ns |  0.86 ns |  0.51 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     | 3           |   667.5 ns |  1.85 ns |  1.22 ns |  1.96 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 3           | 1,437.2 ns | 40.29 ns | 26.65 ns |  4.22 |    0.07 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     | 3           |   641.4 ns |  0.71 ns |  0.37 ns |  1.88 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 3           | 3,484.6 ns | 78.75 ns | 52.09 ns | 10.24 |    0.15 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 3           | 1,041.4 ns |  2.88 ns |  1.90 ns |  3.06 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 3           | 3,084.0 ns |  7.63 ns |  5.04 ns |  9.06 |    0.02 | 0.0229 |    2216 B |       19.79 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 3           |         NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 3           |         NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
|                          |            |                |             |             |            |          |          |       |         |        |           |             |
| Serialize_Small          | MediumRun  | 15             | 2           | 10          |   340.5 ns |  0.36 ns |  0.52 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | MediumRun  | 15             | 2           | 10          |   663.1 ns |  0.54 ns |  0.76 ns |  1.95 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | MediumRun  | 15             | 2           | 10          | 1,462.4 ns | 23.03 ns | 34.47 ns |  4.30 |    0.10 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | MediumRun  | 15             | 2           | 10          |   641.0 ns |  1.23 ns |  1.72 ns |  1.88 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | MediumRun  | 15             | 2           | 10          | 3,523.7 ns | 46.95 ns | 70.27 ns | 10.35 |    0.20 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | MediumRun  | 15             | 2           | 10          | 1,033.8 ns |  1.09 ns |  1.49 ns |  3.04 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | MediumRun  | 15             | 2           | 10          | 3,050.6 ns | 17.22 ns | 24.14 ns |  8.96 |    0.07 | 0.0229 |    2216 B |       19.79 |
| MaskObject_Medium        | MediumRun  | 15             | 2           | 10          |         NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |
| MaskObject_Large         | MediumRun  | 15             | 2           | 10          |         NA |       NA |       NA |     ? |       ? |     NA |        NA |           ? |

Benchmarks with issues:
  SerializationBenchmarks.MaskObject_Medium: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Large: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Medium: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  SerializationBenchmarks.MaskObject_Large: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
