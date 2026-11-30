```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  12.663 μs |  1.3705 μs | 0.0751 μs |  1.00 |    0.00 |  0.7629 |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  81.633 μs | 17.8781 μs | 0.9800 μs |  6.45 |    0.07 |  5.1270 |   87025 B |        6.77 |
| Stream_LargeDataset_1000Items           | 775.966 μs | 94.8886 μs | 5.2012 μs | 61.28 |    0.48 | 48.8281 |  828636 B |       64.42 |
| Stream_WithPipelineBehaviors            |  68.646 μs |  3.6918 μs | 0.2024 μs |  5.42 |    0.03 |  3.0518 |   51553 B |        4.01 |
| Stream_MaterializeToList_100Items       |  87.999 μs | 15.1490 μs | 0.8304 μs |  6.95 |    0.07 |  5.7373 |   96841 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  83.448 μs |  2.4303 μs | 0.1332 μs |  6.59 |    0.04 |  5.1270 |   87025 B |        6.77 |
| Stream_WithCancellation_EarlyExit       | 128.977 μs |  4.2355 μs | 0.2322 μs | 10.19 |    0.05 |  6.1035 |  102489 B |        7.97 |
| Stream_DirectHandlerInvocation_NoEncina |   4.042 μs |  0.3724 μs | 0.0204 μs |  0.32 |    0.00 |  0.0229 |     400 B |        0.03 |
