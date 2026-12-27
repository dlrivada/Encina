```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                                | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error       | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|-------------------------------------- |----------- |--------------- |------------ |------------ |------------:|------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| &#39;Key generation (simple query)&#39;       | Job-YFEFPZ | 10             | Default     | 3           | 21,384.8 ns | 2,781.23 ns | 1,839.61 ns |  1.00 |    0.00 | 0.4272 | 0.1526 |    8448 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | Job-YFEFPZ | 10             | Default     | 3           | 36,335.4 ns | 2,517.10 ns | 1,664.91 ns |  1.71 |    0.15 | 0.8545 | 0.3052 |   16128 B |        1.91 |
| &#39;Key generation with tenant&#39;          | Job-YFEFPZ | 10             | Default     | 3           | 32,482.3 ns |   883.93 ns |   584.67 ns |  1.53 |    0.12 | 0.8545 | 0.2441 |   16305 B |        1.93 |
| &#39;Cache hit (memory)&#39;                  | Job-YFEFPZ | 10             | Default     | 3           | 19,095.6 ns | 1,781.79 ns | 1,178.54 ns |  0.90 |    0.09 | 0.4272 | 0.1526 |    8592 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | Job-YFEFPZ | 10             | Default     | 3           |    300.2 ns |     2.87 ns |     1.90 ns |  0.01 |    0.00 | 0.0072 |      - |     120 B |        0.01 |
| &#39;CachedDataReader read (5 rows)&#39;      | Job-YFEFPZ | 10             | Default     | 3           |  7,480.4 ns |    34.82 ns |    23.03 ns |  0.35 |    0.03 | 0.1602 |      - |    2712 B |        0.32 |
| &#39;CachedDataReader read (1000 rows)&#39;   | Job-YFEFPZ | 10             | Default     | 3           | 31,521.9 ns | 1,007.92 ns |   666.68 ns |  1.48 |    0.12 | 0.4883 |      - |    8592 B |        1.02 |
|                                       |            |                |             |             |             |             |             |       |         |        |        |           |             |
| &#39;Key generation (simple query)&#39;       | MediumRun  | 15             | 2           | 10          | 20,467.3 ns | 1,253.01 ns | 1,875.45 ns |  1.00 |    0.00 | 0.4272 | 0.1526 |    7424 B |        1.00 |
| &#39;Key generation (complex JOIN query)&#39; | MediumRun  | 15             | 2           | 10          | 36,960.5 ns | 2,713.08 ns | 4,060.82 ns |  1.82 |    0.26 | 0.8545 | 0.3052 |   14336 B |        1.93 |
| &#39;Key generation with tenant&#39;          | MediumRun  | 15             | 2           | 10          | 32,761.6 ns | 1,680.61 ns | 2,515.46 ns |  1.61 |    0.19 | 0.8850 | 0.2136 |   15281 B |        2.06 |
| &#39;Cache hit (memory)&#39;                  | MediumRun  | 15             | 2           | 10          | 21,462.1 ns | 1,206.29 ns | 1,805.52 ns |  1.06 |    0.13 | 0.4272 | 0.1526 |    7568 B |        1.02 |
| &#39;Cache miss (memory)&#39;                 | MediumRun  | 15             | 2           | 10          |    290.6 ns |     1.81 ns |     2.65 ns |  0.01 |    0.00 | 0.0072 |      - |     120 B |        0.02 |
| &#39;CachedDataReader read (5 rows)&#39;      | MediumRun  | 15             | 2           | 10          |  7,460.7 ns |    82.97 ns |   124.18 ns |  0.37 |    0.03 | 0.1602 |      - |    2712 B |        0.37 |
| &#39;CachedDataReader read (1000 rows)&#39;   | MediumRun  | 15             | 2           | 10          | 32,747.4 ns |   433.54 ns |   648.91 ns |  1.61 |    0.15 | 0.4883 |      - |    8592 B |        1.16 |
