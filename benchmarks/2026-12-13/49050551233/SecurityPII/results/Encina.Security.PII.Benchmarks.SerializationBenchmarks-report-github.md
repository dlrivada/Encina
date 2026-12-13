```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     | 3           |   421.7 ns |  2.42 ns |  1.44 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     | 3           |   923.0 ns |  4.14 ns |  2.74 ns |  2.19 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 3           | 2,021.6 ns | 16.84 ns | 10.02 ns |  4.79 |    0.03 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     | 3           |   919.9 ns | 14.09 ns |  8.38 ns |  2.18 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 3           | 4,731.1 ns | 78.04 ns | 40.82 ns | 11.22 |    0.10 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 3           | 1,773.2 ns |  6.79 ns |  4.49 ns |  4.20 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 3           | 4,662.5 ns | 27.54 ns | 18.22 ns | 11.06 |    0.05 | 0.1297 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 3           |         NA |       NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 3           |         NA |       NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
|                          |            |                |             |             |            |          |          |       |         |        |        |           |             |
| Serialize_Small          | MediumRun  | 15             | 2           | 10          |   425.3 ns |  2.37 ns |  3.55 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | MediumRun  | 15             | 2           | 10          |   913.2 ns |  3.57 ns |  5.12 ns |  2.15 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | MediumRun  | 15             | 2           | 10          | 1,970.6 ns | 18.59 ns | 26.66 ns |  4.63 |    0.07 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | MediumRun  | 15             | 2           | 10          |   893.2 ns | 20.16 ns | 29.55 ns |  2.10 |    0.07 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | MediumRun  | 15             | 2           | 10          | 4,687.1 ns | 20.83 ns | 31.17 ns | 11.02 |    0.12 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | MediumRun  | 15             | 2           | 10          | 1,742.8 ns |  6.55 ns |  9.60 ns |  4.10 |    0.04 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | MediumRun  | 15             | 2           | 10          | 4,888.3 ns | 62.00 ns | 86.92 ns | 11.50 |    0.22 | 0.1297 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | MediumRun  | 15             | 2           | 10          |         NA |       NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | MediumRun  | 15             | 2           | 10          |         NA |       NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |

Benchmarks with issues:
  SerializationBenchmarks.MaskObject_Medium: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Large: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Medium: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  SerializationBenchmarks.MaskObject_Large: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
