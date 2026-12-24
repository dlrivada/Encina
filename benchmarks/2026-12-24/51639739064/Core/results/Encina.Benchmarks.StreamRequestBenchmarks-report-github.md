```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   5.266 μs |  0.3142 μs | 0.0172 μs |  1.00 |    0.00 |  0.7401 |      - |   12488 B |        1.00 |
| Stream_MediumDataset_100Items           |  36.485 μs |  3.6230 μs | 0.1986 μs |  6.93 |    0.04 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_LargeDataset_1000Items           | 358.166 μs | 43.1896 μs | 2.3674 μs | 68.01 |    0.43 | 48.3398 |      - |  812419 B |       65.06 |
| Stream_WithPipelineBehaviors            |  31.502 μs |  1.1942 μs | 0.0655 μs |  5.98 |    0.02 |  2.9297 |      - |   49993 B |        4.00 |
| Stream_MaterializeToList_100Items       |  39.644 μs | 23.2782 μs | 1.2760 μs |  7.53 |    0.21 |  5.9204 | 0.0610 |   99841 B |        7.99 |
| Stream_CountOnly_NoMaterialization      |  36.873 μs |  9.6580 μs | 0.5294 μs |  7.00 |    0.09 |  5.0659 |      - |   85209 B |        6.82 |
| Stream_WithCancellation_EarlyExit       |  54.312 μs |  3.6493 μs | 0.2000 μs | 10.31 |    0.04 |  5.9814 | 0.1831 |  100673 B |        8.06 |
| Stream_DirectHandlerInvocation_NoEncina |   1.768 μs |  0.2352 μs | 0.0129 μs |  0.34 |    0.00 |  0.0210 |      - |     352 B |        0.03 |
