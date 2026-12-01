```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,178.1 ns |  14.70 ns |  9.73 ns |  1.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   795.0 ns |   6.22 ns |  4.12 ns |  0.67 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   809.3 ns |   5.21 ns |  3.45 ns |  0.69 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,244.9 ns |   5.09 ns |  2.66 ns |  1.06 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,228.4 ns |   6.41 ns |  3.35 ns |  1.04 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   348.2 ns |   3.11 ns |  2.06 ns |  0.30 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   596.6 ns |   5.34 ns |  3.53 ns |  0.51 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |            |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,134.3 ns | 178.66 ns |  9.79 ns |  1.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   817.6 ns |  91.66 ns |  5.02 ns |  0.72 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   790.4 ns |  82.67 ns |  4.53 ns |  0.70 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,218.9 ns | 227.14 ns | 12.45 ns |  1.07 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,218.3 ns |  97.69 ns |  5.35 ns |  1.07 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   351.3 ns |  48.34 ns |  2.65 ns |  0.31 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   600.1 ns |  18.61 ns |  1.02 ns |  0.53 | 0.0763 |    1280 B |        1.31 |
