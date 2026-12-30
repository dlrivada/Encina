```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   6.404 μs |  0.5440 μs | 0.0298 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  42.116 μs |  1.3608 μs | 0.0746 μs |  6.58 |    0.03 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 409.099 μs | 86.3135 μs | 4.7311 μs | 63.88 |    0.69 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  35.092 μs |  2.4479 μs | 0.1342 μs |  5.48 |    0.03 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  46.489 μs |  2.1029 μs | 0.1153 μs |  7.26 |    0.03 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  42.526 μs |  9.2186 μs | 0.5053 μs |  6.64 |    0.07 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  59.946 μs | 14.2882 μs | 0.7832 μs |  9.36 |    0.11 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.850 μs |  0.4253 μs | 0.0233 μs |  0.29 |    0.00 |  0.0210 |      - |     352 B |        0.03 |
