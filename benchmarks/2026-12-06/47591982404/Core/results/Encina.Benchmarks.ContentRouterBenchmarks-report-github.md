```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |---------:|---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 3           | 909.7 ns | 12.27 ns |  7.30 ns | 912.2 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 3           | 634.1 ns |  2.37 ns |  1.24 ns | 634.2 ns |  0.70 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 3           | 626.2 ns |  3.46 ns |  2.29 ns | 625.8 ns |  0.69 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 3           | 977.4 ns |  8.38 ns |  5.54 ns | 979.1 ns |  1.07 |    0.01 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 3           | 980.6 ns |  8.66 ns |  5.15 ns | 980.1 ns |  1.08 |    0.01 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 3           | 280.1 ns |  3.74 ns |  2.23 ns | 280.2 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 3           | 487.8 ns |  7.60 ns |  5.03 ns | 486.9 ns |  0.54 |    0.01 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |             |          |          |          |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | MediumRun  | 15             | 2           | 10          | 940.3 ns | 18.17 ns | 26.06 ns | 959.5 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | MediumRun  | 15             | 2           | 10          | 646.9 ns |  4.03 ns |  5.90 ns | 647.4 ns |  0.69 |    0.02 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | MediumRun  | 15             | 2           | 10          | 627.6 ns |  1.79 ns |  2.69 ns | 627.0 ns |  0.67 |    0.02 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | MediumRun  | 15             | 2           | 10          | 986.5 ns |  5.11 ns |  7.49 ns | 984.1 ns |  1.05 |    0.03 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | MediumRun  | 15             | 2           | 10          | 975.2 ns |  5.30 ns |  7.77 ns | 974.3 ns |  1.04 |    0.03 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | MediumRun  | 15             | 2           | 10          | 279.8 ns |  3.65 ns |  5.23 ns | 279.3 ns |  0.30 |    0.01 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | MediumRun  | 15             | 2           | 10          | 501.1 ns |  5.66 ns |  8.30 ns | 499.0 ns |  0.53 |    0.02 | 0.0763 |    1280 B |        1.31 |
