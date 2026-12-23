```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   8.671 μs |  2.2531 μs | 0.1235 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  62.760 μs |  7.3500 μs | 0.4029 μs |  7.24 |    0.10 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 595.484 μs | 50.8599 μs | 2.7878 μs | 68.68 |    0.89 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  49.284 μs |  2.2854 μs | 0.1253 μs |  5.68 |    0.07 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  67.638 μs | 28.4935 μs | 1.5618 μs |  7.80 |    0.18 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  63.749 μs | 16.5424 μs | 0.9067 μs |  7.35 |    0.13 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  89.468 μs |  4.9627 μs | 0.2720 μs | 10.32 |    0.13 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.813 μs |  0.3741 μs | 0.0205 μs |  0.32 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
