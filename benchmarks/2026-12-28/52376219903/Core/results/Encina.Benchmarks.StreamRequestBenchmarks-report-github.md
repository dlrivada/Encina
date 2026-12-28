```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   5.865 μs |  1.5759 μs | 0.0864 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  40.217 μs |  6.7028 μs | 0.3674 μs |  6.86 |    0.10 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 382.663 μs | 84.8565 μs | 4.6513 μs | 65.26 |    1.08 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  34.723 μs |  5.9747 μs | 0.3275 μs |  5.92 |    0.09 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  42.694 μs | 17.0072 μs | 0.9322 μs |  7.28 |    0.17 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  40.382 μs |  4.0782 μs | 0.2235 μs |  6.89 |    0.09 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  59.960 μs | 29.7566 μs | 1.6311 μs | 10.22 |    0.27 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.807 μs |  0.3298 μs | 0.0181 μs |  0.31 |    0.00 |  0.0210 |      - |     352 B |        0.03 |
