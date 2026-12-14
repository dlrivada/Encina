```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.849 μs |  0.9441 μs | 0.0517 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  76.398 μs | 10.6620 μs | 0.5844 μs |  6.45 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 724.834 μs | 77.3748 μs | 4.2412 μs | 61.17 |    0.39 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  63.740 μs | 22.9643 μs | 1.2588 μs |  5.38 |    0.09 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  80.551 μs |  3.3024 μs | 0.1810 μs |  6.80 |    0.03 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  77.818 μs | 13.8003 μs | 0.7564 μs |  6.57 |    0.06 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 112.090 μs |  9.3688 μs | 0.5135 μs |  9.46 |    0.05 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.376 μs |  1.3526 μs | 0.0741 μs |  0.28 |    0.01 |  0.0153 |      - |     352 B |        0.03 |
