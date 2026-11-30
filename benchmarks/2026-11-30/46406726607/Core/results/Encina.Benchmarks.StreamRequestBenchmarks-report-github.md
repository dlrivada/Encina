```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  12.227 μs |  0.6664 μs | 0.0365 μs |  1.00 |    0.00 |  0.7629 |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  79.739 μs |  3.1845 μs | 0.1746 μs |  6.52 |    0.02 |  5.1270 |   87025 B |        6.77 |
| Stream_LargeDataset_1000Items           | 774.024 μs | 92.8880 μs | 5.0915 μs | 63.30 |    0.40 | 48.8281 |  828636 B |       64.42 |
| Stream_WithPipelineBehaviors            |  67.643 μs |  6.1037 μs | 0.3346 μs |  5.53 |    0.03 |  3.0518 |   51553 B |        4.01 |
| Stream_MaterializeToList_100Items       |  83.336 μs | 10.6939 μs | 0.5862 μs |  6.82 |    0.05 |  5.7373 |   96841 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  86.565 μs | 26.5030 μs | 1.4527 μs |  7.08 |    0.10 |  5.1270 |   87025 B |        6.77 |
| Stream_WithCancellation_EarlyExit       | 125.192 μs |  7.5928 μs | 0.4162 μs | 10.24 |    0.04 |  6.1035 |  102801 B |        7.99 |
| Stream_DirectHandlerInvocation_NoEncina |   3.976 μs |  0.3349 μs | 0.0184 μs |  0.33 |    0.00 |  0.0229 |     400 B |        0.03 |
