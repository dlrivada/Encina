```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.623 μs | 0.0533 μs | 0.0781 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  73.913 μs | 0.6959 μs | 0.9525 μs |  6.96 |    0.10 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 698.860 μs | 1.9973 μs | 2.8000 μs | 65.79 |    0.54 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  62.204 μs | 0.3475 μs | 0.5094 μs |  5.86 |    0.06 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  79.506 μs | 1.6440 μs | 2.4606 μs |  7.48 |    0.23 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  73.707 μs | 0.8115 μs | 1.1638 μs |  6.94 |    0.12 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 108.281 μs | 0.5033 μs | 0.7219 μs | 10.19 |    0.10 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.227 μs | 0.0257 μs | 0.0377 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
