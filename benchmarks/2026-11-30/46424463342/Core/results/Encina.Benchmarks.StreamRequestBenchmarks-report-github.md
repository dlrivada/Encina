```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   9.496 μs |  1.5982 μs | 0.0876 μs |  1.00 |    0.01 |  0.7629 |      - |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  62.164 μs |  4.0617 μs | 0.2226 μs |  6.55 |    0.06 |  5.1270 |      - |   87025 B |        6.77 |
| Stream_LargeDataset_1000Items           | 590.268 μs | 76.0572 μs | 4.1689 μs | 62.17 |    0.62 | 48.8281 |      - |  828636 B |       64.42 |
| Stream_WithPipelineBehaviors            |  50.680 μs |  5.1261 μs | 0.2810 μs |  5.34 |    0.05 |  3.0518 |      - |   51553 B |        4.01 |
| Stream_MaterializeToList_100Items       |  67.939 μs | 12.2073 μs | 0.6691 μs |  7.16 |    0.08 |  5.7373 |      - |   96841 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  63.044 μs |  7.9863 μs | 0.4378 μs |  6.64 |    0.07 |  5.1270 |      - |   87025 B |        6.77 |
| Stream_WithCancellation_EarlyExit       |  93.544 μs |  3.1677 μs | 0.1736 μs |  9.85 |    0.08 |  6.1035 | 0.1221 |  102801 B |        7.99 |
| Stream_DirectHandlerInvocation_NoEncina |   3.410 μs |  0.6636 μs | 0.0364 μs |  0.36 |    0.00 |  0.0229 |      - |     400 B |        0.03 |
