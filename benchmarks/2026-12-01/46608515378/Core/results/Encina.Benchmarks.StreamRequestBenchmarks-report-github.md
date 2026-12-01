```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   9.677 μs |   0.4427 μs | 0.0243 μs |  1.00 |    0.00 |  0.7629 |      - |   12864 B |        1.00 |
| Stream_MediumDataset_100Items           |  64.278 μs |  14.2694 μs | 0.7822 μs |  6.64 |    0.07 |  5.1270 |      - |   87025 B |        6.77 |
| Stream_LargeDataset_1000Items           | 623.252 μs | 130.2333 μs | 7.1385 μs | 64.40 |    0.65 | 48.8281 |      - |  828636 B |       64.42 |
| Stream_WithPipelineBehaviors            |  51.229 μs |   4.3039 μs | 0.2359 μs |  5.29 |    0.02 |  3.0518 |      - |   51553 B |        4.01 |
| Stream_MaterializeToList_100Items       |  66.604 μs |   9.1452 μs | 0.5013 μs |  6.88 |    0.05 |  5.7373 |      - |   96841 B |        7.53 |
| Stream_CountOnly_NoMaterialization      |  66.174 μs |   3.1115 μs | 0.1706 μs |  6.84 |    0.02 |  5.1270 |      - |   87025 B |        6.77 |
| Stream_WithCancellation_EarlyExit       |  94.716 μs |  10.5255 μs | 0.5769 μs |  9.79 |    0.06 |  6.1035 | 0.1221 |  102489 B |        7.97 |
| Stream_DirectHandlerInvocation_NoEncina |   3.307 μs |   0.4943 μs | 0.0271 μs |  0.34 |    0.00 |  0.0229 |      - |     400 B |        0.03 |
