```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     41.31 ns |     4.178 ns |   0.229 ns |     1.38 |    0.02 | 0.0044 |     112 B |        1.00 |
| DirectCall              |     30.04 ns |     6.327 ns |   0.347 ns |     1.00 |    0.00 | 0.0045 |     112 B |        1.00 |
| ExpressionCompilation   | 64,448.82 ns | 3,961.148 ns | 217.124 ns | 2,145.66 |   22.23 | 0.1221 |    5270 B |       47.05 |
| GenericTypeConstruction |    127.21 ns |     2.207 ns |   0.121 ns |     4.24 |    0.04 | 0.0069 |     176 B |        1.57 |
| MethodInfoInvoke        |     84.40 ns |     8.537 ns |   0.468 ns |     2.81 |    0.03 | 0.0069 |     176 B |        1.57 |
