```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.710 μs |  0.8010 μs | 0.0439 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  75.558 μs |  9.9674 μs | 0.5463 μs |  7.06 |    0.05 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 720.727 μs | 92.9433 μs | 5.0945 μs | 67.30 |    0.48 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  63.274 μs |  1.6939 μs | 0.0929 μs |  5.91 |    0.02 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  78.206 μs | 17.9368 μs | 0.9832 μs |  7.30 |    0.08 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  76.448 μs |  7.2645 μs | 0.3982 μs |  7.14 |    0.04 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 112.854 μs | 15.6070 μs | 0.8555 μs | 10.54 |    0.08 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.251 μs |  0.2459 μs | 0.0135 μs |  0.30 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
