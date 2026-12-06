```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |-----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     | 3           |   434.4 ns |   2.15 ns |  1.28 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     | 3           |   910.1 ns |   6.61 ns |  3.93 ns |  2.09 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 3           | 2,001.0 ns |  28.93 ns | 17.21 ns |  4.61 |    0.04 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     | 3           |   899.7 ns |   2.87 ns |  1.90 ns |  2.07 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 3           | 4,798.3 ns | 125.90 ns | 83.28 ns | 11.05 |    0.19 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 3           | 1,763.1 ns |  15.17 ns | 10.03 ns |  4.06 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 3           | 4,736.1 ns |  29.09 ns | 17.31 ns | 10.90 |    0.05 | 0.1297 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 3           |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 3           |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
|                          |            |                |             |             |            |           |          |       |         |        |        |           |             |
| Serialize_Small          | MediumRun  | 15             | 2           | 10          |   426.2 ns |   2.14 ns |  3.13 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | MediumRun  | 15             | 2           | 10          |   916.3 ns |   2.89 ns |  3.96 ns |  2.15 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | MediumRun  | 15             | 2           | 10          | 2,038.4 ns |  10.24 ns | 15.02 ns |  4.78 |    0.05 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | MediumRun  | 15             | 2           | 10          |   942.0 ns |  15.31 ns | 21.95 ns |  2.21 |    0.05 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | MediumRun  | 15             | 2           | 10          | 4,916.3 ns |  25.60 ns | 35.89 ns | 11.54 |    0.12 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | MediumRun  | 15             | 2           | 10          | 1,765.3 ns |  11.85 ns | 16.61 ns |  4.14 |    0.05 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | MediumRun  | 15             | 2           | 10          | 4,809.4 ns |  21.62 ns | 31.70 ns | 11.29 |    0.11 | 0.1297 |      - |    2216 B |       19.79 |
| MaskObject_Medium        | MediumRun  | 15             | 2           | 10          |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |
| MaskObject_Large         | MediumRun  | 15             | 2           | 10          |         NA |        NA |       NA |     ? |       ? |     NA |     NA |        NA |           ? |

Benchmarks with issues:
  SerializationBenchmarks.MaskObject_Medium: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Large: Job-YFEFPZ(IterationCount=10, WarmupCount=3)
  SerializationBenchmarks.MaskObject_Medium: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
  SerializationBenchmarks.MaskObject_Large: MediumRun(IterationCount=15, LaunchCount=2, WarmupCount=10)
