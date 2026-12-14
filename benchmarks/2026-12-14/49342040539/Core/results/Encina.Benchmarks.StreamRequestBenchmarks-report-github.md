```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.057 μs |  0.4183 μs | 0.0229 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  77.001 μs |  4.1540 μs | 0.2277 μs |  6.96 |    0.02 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 727.829 μs | 67.9619 μs | 3.7252 μs | 65.83 |    0.31 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  61.635 μs |  3.4374 μs | 0.1884 μs |  5.57 |    0.02 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  79.911 μs | 20.0264 μs | 1.0977 μs |  7.23 |    0.09 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  77.664 μs |  7.2630 μs | 0.3981 μs |  7.02 |    0.03 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 113.898 μs |  6.7030 μs | 0.3674 μs | 10.30 |    0.03 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.353 μs |  0.4864 μs | 0.0267 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
