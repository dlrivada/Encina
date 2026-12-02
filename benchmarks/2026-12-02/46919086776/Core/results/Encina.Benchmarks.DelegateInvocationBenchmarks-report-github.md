```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     32.32 ns |    18.510 ns |   1.015 ns |     1.31 |    0.04 | 0.0013 |      - |     112 B |        1.00 |
| DirectCall              |     24.68 ns |     1.115 ns |   0.061 ns |     1.00 |    0.00 | 0.0013 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 26,454.70 ns | 5,756.031 ns | 315.507 ns | 1,072.13 |   11.31 | 0.0610 | 0.0305 |    5287 B |       47.21 |
| GenericTypeConstruction |    104.85 ns |    83.457 ns |   4.575 ns |     4.25 |    0.16 | 0.0020 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     67.86 ns |     7.282 ns |   0.399 ns |     2.75 |    0.02 | 0.0020 |      - |     176 B |        1.57 |
