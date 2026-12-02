```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|---------------------------------------- |-----------:|-----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| Stream_SmallDataset_10Items             |  11.392 μs |  0.9409 μs | 0.0516 μs |  1.00 |    0.00 |  0.7477 |      - |   12680 B |        1.00 |
| Stream_MediumDataset_100Items           |  81.883 μs |  7.4575 μs | 0.4088 μs |  7.19 |    0.04 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_LargeDataset_1000Items           | 761.964 μs | 55.0091 μs | 3.0152 μs | 66.89 |    0.35 | 47.8516 |      - |  812611 B |       64.09 |
| Stream_WithPipelineBehaviors            |  64.606 μs |  5.1905 μs | 0.2845 μs |  5.67 |    0.03 |  2.9297 |      - |   50313 B |        3.97 |
| Stream_MaterializeToList_100Items       |  84.415 μs |  4.7126 μs | 0.2583 μs |  7.41 |    0.04 |  5.6152 |      - |   94433 B |        7.45 |
| Stream_CountOnly_NoMaterialization      |  78.137 μs |  3.9759 μs | 0.2179 μs |  6.86 |    0.03 |  5.0049 |      - |   85401 B |        6.74 |
| Stream_WithCancellation_EarlyExit       | 118.065 μs | 12.9240 μs | 0.7084 μs | 10.36 |    0.07 |  5.9814 | 0.1221 |  100865 B |        7.95 |
| Stream_DirectHandlerInvocation_NoEncina |   3.670 μs |  0.1711 μs | 0.0094 μs |  0.32 |    0.00 |  0.0229 |      - |     384 B |        0.03 |
