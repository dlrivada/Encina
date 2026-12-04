```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |   7.355 μs |   0.7293 μs |  0.0400 μs |  1.00 |    0.00 |  0.7553 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  50.014 μs |   8.2023 μs |  0.4496 μs |  6.80 |    0.06 |  5.0659 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 497.071 μs | 296.6260 μs | 16.2591 μs | 67.59 |    1.94 | 48.3398 | 0.4883 |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  43.272 μs |   6.4965 μs |  0.3561 μs |  5.88 |    0.05 |  2.9907 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  51.385 μs |  17.4734 μs |  0.9578 μs |  6.99 |    0.12 |  5.6152 | 0.0610 |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  48.470 μs |  19.6021 μs |  1.0745 μs |  6.59 |    0.13 |  5.0659 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       |  69.743 μs |  10.1827 μs |  0.5581 μs |  9.48 |    0.08 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   2.431 μs |   0.2748 μs |  0.0151 μs |  0.33 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
