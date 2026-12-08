```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|---------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,232.2 ns | 13.37 ns | 8.85 ns |  1.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   787.7 ns |  4.76 ns | 3.15 ns |  0.64 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   785.2 ns |  3.63 ns | 2.40 ns |  0.64 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,354.9 ns |  7.53 ns | 4.48 ns |  1.10 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,335.7 ns | 13.93 ns | 9.22 ns |  1.08 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   368.7 ns |  4.82 ns | 3.19 ns |  0.30 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   646.6 ns |  8.22 ns | 5.44 ns |  0.52 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |            |          |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,247.9 ns | 82.02 ns | 4.50 ns |  1.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   775.7 ns | 66.34 ns | 3.64 ns |  0.62 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   773.9 ns | 50.61 ns | 2.77 ns |  0.62 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,295.3 ns | 41.49 ns | 2.27 ns |  1.04 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,320.7 ns |  6.69 ns | 0.37 ns |  1.06 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   373.1 ns | 17.43 ns | 0.96 ns |  0.30 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   647.8 ns | 85.75 ns | 4.70 ns |  0.52 | 0.0763 |    1280 B |        1.31 |
