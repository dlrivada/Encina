```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.061 μs |   0.5375 μs | 0.0295 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  47.500 μs |   4.3001 μs | 0.2357 μs |  6.73 |    0.04 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 448.128 μs | 105.1381 μs | 5.7630 μs | 63.46 |    0.74 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  40.808 μs |   2.0607 μs | 0.1130 μs |  5.78 |    0.03 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  51.396 μs |   4.0829 μs | 0.2238 μs |  7.28 |    0.04 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  47.419 μs |   8.4572 μs | 0.4636 μs |  6.72 |    0.06 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  71.809 μs |  19.1085 μs | 1.0474 μs | 10.17 |    0.13 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.280 μs |   0.1512 μs | 0.0083 μs |  0.32 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
