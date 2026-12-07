```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     44.12 ns |     7.402 ns |   0.406 ns |     1.45 |    0.01 | 0.0013 |     112 B |        1.00 |
| DirectCall              |     30.39 ns |     3.959 ns |   0.217 ns |     1.00 |    0.00 | 0.0013 |     112 B |        1.00 |
| ExpressionCompilation   | 33,095.56 ns | 9,110.243 ns | 499.363 ns | 1,089.10 |   15.76 | 0.0610 |    5287 B |       47.21 |
| GenericTypeConstruction |    130.00 ns |    48.015 ns |   2.632 ns |     4.28 |    0.08 | 0.0019 |     176 B |        1.57 |
| MethodInfoInvoke        |     92.48 ns |     4.797 ns |   0.263 ns |     3.04 |    0.02 | 0.0020 |     176 B |        1.57 |
