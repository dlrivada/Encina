```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  10.968 μs |   1.9946 μs | 0.1093 μs |  1.00 |    0.00 |  0.7324 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  77.077 μs |  21.5116 μs | 1.1791 μs |  7.03 |    0.11 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 723.170 μs | 175.8687 μs | 9.6400 μs | 65.94 |    0.95 | 47.8516 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  66.002 μs |   7.8287 μs | 0.4291 μs |  6.02 |    0.06 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  79.633 μs |   4.3223 μs | 0.2369 μs |  7.26 |    0.07 |  5.8594 |      - |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  76.262 μs |   6.4270 μs | 0.3523 μs |  6.95 |    0.07 |  5.0049 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       | 111.686 μs |  11.7731 μs | 0.6453 μs | 10.18 |    0.10 |  5.9814 | 0.1221 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   3.417 μs |   0.2914 μs | 0.0160 μs |  0.31 |    0.00 |  0.0191 |      - |     352 B |        0.03 |
