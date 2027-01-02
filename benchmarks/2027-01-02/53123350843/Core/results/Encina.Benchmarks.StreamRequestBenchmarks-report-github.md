```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.868 μs |   1.0807 μs | 0.0592 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  75.601 μs |   3.2976 μs | 0.1808 μs |  6.96 |    0.04 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 715.379 μs | 147.7732 μs | 8.0999 μs | 65.82 |    0.72 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  66.234 μs |  13.8648 μs | 0.7600 μs |  6.09 |    0.07 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  80.143 μs |   7.9017 μs | 0.4331 μs |  7.37 |    0.05 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  75.421 μs |   5.5613 μs | 0.3048 μs |  6.94 |    0.04 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 110.701 μs |  11.7053 μs | 0.6416 μs | 10.19 |    0.07 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.337 μs |   0.3517 μs | 0.0193 μs |  0.31 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
