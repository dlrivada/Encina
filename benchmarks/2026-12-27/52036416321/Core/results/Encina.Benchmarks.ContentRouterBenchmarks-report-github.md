```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 3           | 1,317.7 ns | 11.58 ns |  7.66 ns |  1.00 |    0.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     | 3           |   723.0 ns |  5.43 ns |  3.59 ns |  0.55 |    0.00 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     | 3           |   711.5 ns |  4.40 ns |  2.91 ns |  0.54 |    0.00 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 3           | 1,406.8 ns | 12.48 ns |  8.26 ns |  1.07 |    0.01 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 3           | 1,296.0 ns | 11.23 ns |  7.43 ns |  0.98 |    0.01 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     | 3           |   359.4 ns |  4.80 ns |  3.18 ns |  0.27 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     | 3           |   608.4 ns |  9.25 ns |  6.12 ns |  0.46 |    0.01 | 0.0763 |    1280 B |        1.23 |
|                              |            |                |             |             |            |          |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | MediumRun  | 15             | 2           | 10          | 1,226.5 ns |  5.80 ns |  8.69 ns |  1.00 |    0.00 | 0.0610 |    1040 B |        1.00 |
| ComplexRoute_FirstMatch      | MediumRun  | 15             | 2           | 10          |   726.5 ns |  2.50 ns |  3.67 ns |  0.59 |    0.01 | 0.0401 |     672 B |        0.65 |
| ComplexRoute_DefaultFallback | MediumRun  | 15             | 2           | 10          |   725.2 ns |  5.64 ns |  8.08 ns |  0.59 |    0.01 | 0.0401 |     672 B |        0.65 |
| ManyRoutes_FirstMatch        | MediumRun  | 15             | 2           | 10          | 1,313.2 ns |  2.90 ns |  4.06 ns |  1.07 |    0.01 | 0.0629 |    1080 B |        1.04 |
| ManyRoutes_LateMatch         | MediumRun  | 15             | 2           | 10          | 1,351.3 ns | 18.40 ns | 25.19 ns |  1.10 |    0.02 | 0.0629 |    1080 B |        1.04 |
| BuildDefinition_Simple       | MediumRun  | 15             | 2           | 10          |   359.5 ns |  3.07 ns |  4.50 ns |  0.29 |    0.00 | 0.0343 |     576 B |        0.55 |
| BuildDefinition_Complex      | MediumRun  | 15             | 2           | 10          |   616.6 ns |  4.20 ns |  6.15 ns |  0.50 |    0.01 | 0.0763 |    1280 B |        1.23 |
