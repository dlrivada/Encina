```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.74 ns |     7.425 ns |   0.407 ns |     1.36 |    0.03 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     16.04 ns |     3.425 ns |   0.188 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 17,526.74 ns | 7,634.756 ns | 418.487 ns | 1,092.75 |   25.19 | 0.3052 | 0.2747 |    5287 B |       47.21 |
| GenericTypeConstruction |     74.40 ns |    55.517 ns |   3.043 ns |     4.64 |    0.17 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     47.26 ns |    21.392 ns |   1.173 ns |     2.95 |    0.07 | 0.0105 |      - |     176 B |        1.57 |
