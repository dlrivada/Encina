```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,219.1 ns |   9.56 ns |  6.32 ns |  1.00 |    0.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   779.0 ns |   1.00 ns |  0.66 ns |  0.64 |    0.00 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   781.9 ns |   4.07 ns |  2.42 ns |  0.64 |    0.00 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,326.8 ns |   8.17 ns |  4.86 ns |  1.09 |    0.01 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,327.1 ns |   9.41 ns |  6.22 ns |  1.09 |    0.01 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   373.4 ns |   1.98 ns |  1.31 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   641.7 ns |   4.14 ns |  2.46 ns |  0.53 |    0.00 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,246.8 ns | 155.00 ns |  8.50 ns |  1.00 |    0.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   834.9 ns |  91.76 ns |  5.03 ns |  0.67 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   782.0 ns |  88.00 ns |  4.82 ns |  0.63 |    0.00 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,275.0 ns | 197.93 ns | 10.85 ns |  1.02 |    0.01 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,327.6 ns | 359.03 ns | 19.68 ns |  1.06 |    0.02 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   370.4 ns |  60.45 ns |  3.31 ns |  0.30 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   624.3 ns | 227.34 ns | 12.46 ns |  0.50 |    0.01 | 0.0763 |    1280 B |        1.31 |
