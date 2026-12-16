```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   9.000 μs |  1.398 μs | 0.0766 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  62.640 μs |  5.578 μs | 0.3058 μs |  6.96 |    0.06 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 597.096 μs | 37.668 μs | 2.0647 μs | 66.35 |    0.53 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  51.788 μs |  6.647 μs | 0.3644 μs |  5.75 |    0.06 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  68.530 μs | 23.539 μs | 1.2902 μs |  7.61 |    0.14 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  63.805 μs |  3.416 μs | 0.1872 μs |  7.09 |    0.06 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  90.388 μs |  1.100 μs | 0.0603 μs | 10.04 |    0.07 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   2.670 μs |  1.535 μs | 0.0841 μs |  0.30 |    0.01 |  0.0191 |      - |     352 B |        0.03 |
